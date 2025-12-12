<template>
  <div>
    <NavigationBar />
    <div class="template-creator-container">
      <div class="header">
        <h1>Создание шаблона</h1>
        <p>Создавайте и управляйте шаблонами для персонажей</p>
      </div>

      <p v-if="templatesError" class="status error">{{ templatesError }}</p>
      <p v-else-if="loadingTemplates" class="status info">Загрузка шаблонов…</p>
      <p v-if="statusError" class="status error">{{ statusError }}</p>
      <p v-if="statusMessage" class="status success">{{ statusMessage }}</p>
      <p v-if="!loadingTemplates && !templatesError && !templates.length" class="status info">
        Шаблоны ещё не созданы
      </p>
      
      <div class="templates-grid">
        <div class="template-card add-template-card" @click="showAddModal = true">
          <div class="add-icon">+</div>
          <p>Добавить шаблон</p>
        </div>

        <input
          ref="uploadInput"
          type="file"
          accept="application/json"
          class="file-input-hidden"
          @change="handleTemplateUpload"
        />
        <div class="template-card add-template-card" @click="triggerTemplateUpload">
          <div class="add-icon">JSON</div>
          <p>Загрузить шаблон</p>
        </div>

        <div 
          v-for="template in templates" 
          :key="template.id" 
          class="template-card"
        >
          <h3>{{ template.name }}</h3>
          <p class="template-description">{{ template.description }}</p>
          <div class="template-actions">
            <button class="btn-constructor" @click="openConstructor(template)">Конструктор</button>
            <button class="btn-edit" @click="editTemplate(template)">Редактировать</button>
            <button class="btn-delete" @click="deleteTemplate(template.id)">Удалить</button>
          </div>
        </div>
        
      </div>
    </div>

    <div v-if="showAddModal" class="modal-overlay" @click="showAddModal = false">
      <div class="modal-content" @click.stop>
        <button class="close-btn" @click="showAddModal = false">×</button>
        <h2>Создать новый шаблон</h2>
        <form @submit.prevent="createTemplate">
          <div class="form-group">
            <label>Название шаблона:</label>
            <input 
              v-model="newTemplate.name" 
              placeholder="Введите название"
              class="form-input"
              required
            />
          </div>
          
          <div class="form-group">
            <label>Описание:</label>
            <textarea 
              v-model="newTemplate.description" 
              placeholder="Введите описание шаблона"
              class="form-textarea"
              rows="4"
            ></textarea>
          </div>
          
          <div class="form-actions">
            <button type="submit" class="btn-primary">Создать шаблон</button>
            <button type="button" class="btn-secondary" @click="showAddModal = false">Отмена</button>
          </div>
        </form>
      </div>
    </div>

    <div v-if="showEditModal" class="modal-overlay" @click="showEditModal = false">
      <div class="modal-content" @click.stop>
        <button class="close-btn" @click="showEditModal = false">×</button>
        <h2>Редактировать шаблон</h2>
        <form @submit.prevent="updateTemplate">
          <div class="form-group">
            <label>Название шаблона:</label>
            <input 
              v-model="editTemplateData.name" 
              placeholder="Введите название"
              class="form-input"
              required
            />
          </div>
          
          <div class="form-group">
            <label>Описание:</label>
            <textarea 
              v-model="editTemplateData.description" 
              placeholder="Введите описание шаблона"
              class="form-textarea"
              rows="4"
            ></textarea>
          </div>
          
          <div class="form-actions">
            <button type="submit" class="btn-primary">Сохранить изменения</button>
            <button type="button" class="btn-secondary" @click="showEditModal = false">Отмена</button>
          </div>
        </form>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, onMounted } from 'vue';
import { useRouter } from 'vue-router';
import NavigationBar from '../components/NavigationBar.vue';
import api from '../services/api';
import { TemplateResponse, TemplateExportModel } from '../types/template';
import { useAuthStore } from '../stores/authStore';
import { useTemplateImportStore } from '../stores/templateImportStore';
import { decodeUserIdFromToken } from '../utils/auth';

interface TemplateSummary {
  id: number;
  name: string;
  description: string;
  isDraft?: boolean;
  authorId?: number | null;
  authorName?: string;
  createdAt?: string | null;
}

const router = useRouter();
const auth = useAuthStore();
const templateImportStore = useTemplateImportStore();

const showAddModal = ref(false);
const showEditModal = ref(false);

const loadingTemplates = ref(false);
const templatesError = ref('');
const statusMessage = ref('');
const statusError = ref('');
const uploadInput = ref<HTMLInputElement | null>(null);

const newTemplate = reactive({
  name: '',
  description: ''
});

const editTemplateData = reactive({
  id: 0,
  name: '',
  description: ''
});

const templates = ref<TemplateSummary[]>([]);

function resolveCurrentUserId(): number | null {
  if (auth.userId) {
    return auth.userId;
  }

  const decoded = decodeUserIdFromToken(auth.token);
  if (decoded) {
    auth.setUserId(decoded);
    return decoded;
  }

  return null;
}

function coerceNumber(value: unknown, fallback = 0): number {
  const numeric = typeof value === 'string' ? Number(value) : value;
  return Number.isFinite(numeric) ? Number(numeric) : fallback;
}

function coerceObject(value: unknown): Record<string, unknown> {
  if (!value) {
    return {};
  }
  if (typeof value === 'string') {
    try {
      return JSON.parse(value) as Record<string, unknown>;
    } catch {
      return {};
    }
  }
  if (typeof value === 'object') {
    return value as Record<string, unknown>;
  }
  return {};
}

function normalizeTemplateExport(raw: any): TemplateExportModel | null {
  if (!raw) {
    return null;
  }

  const elementsSource = raw.elements ?? raw.Elements;
  if (!Array.isArray(elementsSource)) {
    return null;
  }

  const elements = elementsSource
    .map((item: any) => {
      const elementTypeId = coerceNumber(item.elementTypeId ?? item.ElementTypeId, NaN);
      if (!Number.isFinite(elementTypeId)) {
        return null;
      }

      const width = coerceNumber(item.width ?? item.Width, 0);
      const height = coerceNumber(item.height ?? item.Height, 0);
      const x = coerceNumber(item.x ?? item.X, 0);
      const y = coerceNumber(item.y ?? item.Y, 0);
      const typeNameRaw = item.elementTypeName ?? item.ElementTypeName ?? 'Элемент';

      return {
        id: coerceNumber(item.id ?? item.Id, 0),
        elementTypeId,
        elementTypeName: typeof typeNameRaw === 'string' ? typeNameRaw : String(typeNameRaw),
        x,
        y,
        width,
        height,
        properties: coerceObject(item.properties ?? item.Properties)
      } as TemplateExportModel['elements'][number];
    })
    .filter(Boolean) as TemplateExportModel['elements'];

  if (!elements.length) {
    return null;
  }

  const titleRaw = raw.title ?? raw.Title ?? 'Импортированный шаблон';
  const descriptionRaw = raw.description ?? raw.Description ?? '';
  const authorId = coerceNumber(raw.authorId ?? raw.AuthorId, NaN);
  const authorNameRaw = raw.authorName ?? raw.AuthorName ?? '';
  const createdAtRaw = raw.createdAt ?? raw.CreatedAt ?? null;

  return {
    id: coerceNumber(raw.id ?? raw.Id, 0),
    title: typeof titleRaw === 'string' && titleRaw.trim() ? titleRaw : 'Импортированный шаблон',
    description: typeof descriptionRaw === 'string' ? descriptionRaw : null,
    authorId: Number.isFinite(authorId) ? authorId : null,
    authorName: typeof authorNameRaw === 'string' ? authorNameRaw : null,
    createdAt: typeof createdAtRaw === 'string' ? createdAtRaw : null,
    elements
  };
}

async function loadTemplates() {
  loadingTemplates.value = true;
  templatesError.value = '';

  const currentUserId = resolveCurrentUserId();
  if (!currentUserId) {
    templates.value = [];
    templatesError.value = 'Не удалось определить пользователя';
    loadingTemplates.value = false;
    return;
  }

  try {
    const { data } = await api.get('/templates');
    const templatesData = data as TemplateResponse[];
    const userTemplates = templatesData.filter(item => item.authorId === currentUserId);
    templates.value = userTemplates.map(item => ({
      id: item.id,
      name: item.title,
      description: item.description ?? '',
      authorId: item.authorId,
      authorName: item.authorName ?? undefined,
      createdAt: item.createdAt ?? null
    }));
  } catch (error) {
    console.error('Ошибка загрузки шаблонов', error);
    templatesError.value = 'Не удалось загрузить шаблоны';
  } finally {
    loadingTemplates.value = false;
  }
}

onMounted(loadTemplates);

const createTemplate = () => {
  statusMessage.value = '';
  statusError.value = '';

  if (newTemplate.name.trim()) {
    const draftTemplate: TemplateSummary = {
      id: Date.now(),
      name: newTemplate.name.trim(),
      description: newTemplate.description.trim(),
      isDraft: true
    };

    newTemplate.name = '';
    newTemplate.description = '';
    showAddModal.value = false;

    openConstructor(draftTemplate);
  }
};

const editTemplate = (template: TemplateSummary) => {
  statusMessage.value = '';
  statusError.value = '';

  editTemplateData.id = template.id;
  editTemplateData.name = template.name;
  editTemplateData.description = template.description;
  showEditModal.value = true;
};

const updateTemplate = async () => {
  if (!editTemplateData.name.trim()) {
    return;
  }

  statusMessage.value = '';
  statusError.value = '';

  try {
  const { data } = await api.get(`/templates/${editTemplateData.id}`);
  const template = data as TemplateResponse;
  const authorId = template.authorId ?? resolveCurrentUserId();

    if (!authorId) {
      statusError.value = 'Не удалось определить автора шаблона';
      return;
    }

    await api.put(`/templates/${editTemplateData.id}`, {
      title: editTemplateData.name.trim(),
      description: editTemplateData.description.trim(),
      authorId,
      elements: template.elements.map(element => ({
        id: element.id,
        elementTypeId: element.elementTypeId,
        x: element.x,
        y: element.y,
        width: element.width,
        height: element.height,
        properties: element.properties
      }))
    });

    statusMessage.value = 'Шаблон обновлён';
    showEditModal.value = false;
    editTemplateData.id = 0;
    editTemplateData.name = '';
    editTemplateData.description = '';
    await loadTemplates();
  } catch (error) {
    console.error('Ошибка обновления шаблона', error);
    statusError.value = 'Не удалось обновить шаблон';
  }
};

const deleteTemplate = async (templateId: number) => {
  if (!confirm('Вы уверены, что хотите удалить этот шаблон?')) {
    return;
  }

  statusMessage.value = '';
  statusError.value = '';

  try {
    await api.delete(`/templates/${templateId}`);
    statusMessage.value = 'Шаблон удалён';
    await loadTemplates();
  } catch (error) {
    console.error('Ошибка удаления шаблона', error);
    statusError.value = 'Не удалось удалить шаблон';
  }
};

const openConstructor = (template: TemplateSummary) => {
  statusMessage.value = '';
  statusError.value = '';

  if (template.isDraft) {
    router.push({
      name: 'TemplateEditor',
      params: { id: 'new' },
      query: {
        name: template.name,
        description: template.description
      }
    });
    return;
  }

  router.push({ name: 'TemplateEditor', params: { id: template.id } });
};

const triggerTemplateUpload = () => {
  uploadInput.value?.click();
};

const handleTemplateUpload = async (event: Event) => {
  const input = event.target as HTMLInputElement;
  const file = input?.files?.[0];
  if (!file) {
    return;
  }

  statusMessage.value = '';
  statusError.value = '';

  try {
    const text = await file.text();
    const parsed = JSON.parse(text);
    const normalized = normalizeTemplateExport(parsed);

    if (!normalized) {
      throw new Error('Invalid template payload');
    }

    templateImportStore.setTemplate(normalized);
    router.push({
      name: 'TemplateEditor',
      params: { id: 'new' },
      query: { import: 'json' }
    });
  } catch (error) {
    console.error('Ошибка загрузки шаблона из файла', error);
    statusError.value = 'Не удалось загрузить шаблон из файла';
  } finally {
    if (input) {
      input.value = '';
    }
  }
};
</script>

<style scoped>
.template-creator-container {
  min-height: 100vh;
  background-color: #F8F4E9;
  padding: 20px;
  font-family: 'Kelly Slab', cursive;
}

.header {
  text-align: center;
  margin-bottom: 2rem;
  color: #2C1810;
}

.header h1 {
  font-size: 2rem;
  margin-bottom: 0.5rem;
}

.header p {
  font-size: 1.1rem;
  opacity: 0.8;
}

.file-input-hidden {
  display: none;
}

.status {
  margin: 0.5rem auto;
  max-width: 600px;
  text-align: center;
  font-size: 0.95rem;
}

.status.info {
  color: #2C1810;
  opacity: 0.8;
}

.status.success {
  color: #2E7D32;
}

.status.error {
  color: #C62828;
}

.templates-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(250px, 1fr));
  gap: 1.5rem;
  max-width: 1200px;
  margin: 0 auto;
}

.template-card {
  background: white;
  border-radius: 12px;
  padding: 1.5rem;
  box-shadow: 0 2px 4px rgba(0, 0, 0, 0.1);
  transition: transform 0.2s ease, box-shadow 0.2s ease;
  cursor: pointer;
  min-height: 140px;
  display: flex;
  flex-direction: column;
  justify-content: space-between;
}

.template-card:hover {
  transform: translateY(-3px);
  box-shadow: 0 4px 8px rgba(0, 0, 0, 0.15);
}

.template-card h3 {
  color: #2C1810;
  margin-bottom: 0.5rem;
  font-size: 1.2rem;
  line-height: 1.3;
}

.template-description {
  color: #666;
  font-size: 0.9rem;
  line-height: 1.2;
  margin-bottom: 1rem;
  display: -webkit-box;
  line-clamp: 2;
  -webkit-line-clamp: 2;
  -webkit-box-orient: vertical;
  overflow: hidden;
}

.template-actions {
  display: flex;
  flex-direction: column;
  gap: 0.5rem;
}

.btn-constructor {
  background: #8B4513;
  color: white;
  border: none;
  padding: 8px 12px;
  border-radius: 4px;
  cursor: pointer;
  font-family: 'Kelly Slab';
  font-size: 0.8rem;
  transition: background 0.3s;
}

.btn-constructor:hover {
  background: #A0522D;
}

.btn-edit {
  background: #8B4513;
  color: white;
  border: none;
  padding: 6px 12px;
  border-radius: 4px;
  cursor: pointer;
  font-family: 'Kelly Slab';
  font-size: 0.8rem;
}

.btn-delete {
  background: #dc3545;
  color: white;
  border: none;
  padding: 6px 12px;
  border-radius: 4px;
  cursor: pointer;
  font-family: 'Kelly Slab';
  font-size: 0.8rem;
}

.add-template-card {
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  border: 2px dashed #8B4513;
  background: transparent;
  min-height: 120px;
  padding: 1rem;
}

.add-icon {
  font-size: 2rem;
  color: #8B4513;
  margin-bottom: 0.5rem;
}

.add-template-card p {
  color: #8B4513;
  font-weight: bold;
  margin: 0;
  font-size: 0.9rem;
  text-align: center;
}

.modal-overlay {
  position: fixed;
  top: 0;
  left: 0;
  right: 0;
  bottom: 0;
  background: rgba(0, 0, 0, 0.5);
  display: flex;
  align-items: center;
  justify-content: center;
  z-index: 1000;
}

.modal-content {
  background: white;
  padding: 1.5rem;
  border-radius: 10px;
  width: 90%;
  max-width: 450px;
  position: relative;
  color: #333;
}

.close-btn {
  position: absolute;
  top: 10px;
  right: 15px;
  background: none;
  border: none;
  font-size: 1.5rem;
  cursor: pointer;
  color: #8B4513;
}

.modal-content h2 {
  margin-bottom: 1.5rem;
  text-align: center;
  color: #2C1810;
  font-size: 1.5rem;
}

.form-group {
  margin-bottom: 1rem;
}

.form-group label {
  display: block;
  margin-bottom: 0.3rem;
  font-weight: bold;
  color: #2C1810;
  font-size: 0.9rem;
}

.form-input,
.form-textarea {
  width: 100%;
  padding: 10px;
  border: 1px solid #ddd;
  border-radius: 6px;
  font-size: 0.9rem;
  font-family: 'Kelly Slab';
  box-sizing: border-box;
}

.form-input:focus,
.form-textarea:focus {
  border-color: #8B4513;
  outline: none;
}

.form-actions {
  display: flex;
  gap: 0.8rem;
  justify-content: center;
  margin-top: 1.5rem;
}

.btn-primary {
  background: #8B4513;
  color: white;
  border: none;
  padding: 10px 20px;
  border-radius: 6px;
  cursor: pointer;
  font-family: 'Kelly Slab';
  font-size: 0.9rem;
  flex: 1;
}

.btn-secondary {
  background: #6c757d;
  color: white;
  border: none;
  padding: 10px 20px;
  border-radius: 6px;
  cursor: pointer;
  font-family: 'Kelly Slab';
  font-size: 0.9rem;
  flex: 1;
}

@media (max-width: 768px) {
  .templates-grid {
    grid-template-columns: repeat(auto-fill, minmax(200px, 1fr));
    gap: 1rem;
  }
  
  .template-card {
    padding: 1rem;
    min-height: 120px;
  }
  
  .template-card h3 {
    font-size: 1.1rem;
  }
  
  .template-description {
    font-size: 0.8rem;
  }
  
  .template-actions {
    flex-direction: column;
    gap: 0.3rem;
  }
  
  .btn-constructor,
  .btn-edit,
  .btn-delete {
    padding: 5px 10px;
    font-size: 0.75rem;
  }
  
  .form-actions {
    flex-direction: column;
  }
}

@media (max-width: 480px) {
  .templates-grid {
    grid-template-columns: 1fr;
  }
  
  .header h1 {
    font-size: 1.7rem;
  }
  
  .header p {
    font-size: 1rem;
  }
}
</style>
