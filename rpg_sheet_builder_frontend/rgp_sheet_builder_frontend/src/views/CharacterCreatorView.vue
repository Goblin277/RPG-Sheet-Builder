<template>
  <div>
    <NavigationBar />
    <div class="character-creator-container">
      <div class="header">
        <h1>Создание персонажа</h1>
        <p>Создавайте и управляйте персонажами по вашим шаблонам</p>
      </div>

      <p v-if="templatesError" class="status error">{{ templatesError }}</p>
      <p v-else-if="loadingTemplates" class="status info">Загрузка шаблонов…</p>
      <p v-if="statusError" class="status error">{{ statusError }}</p>
      <p v-if="statusMessage" class="status success">{{ statusMessage }}</p>
      
      <div class="characters-grid">
        <div class="character-card add-character-card" @click="showAddModal = true">
          <div class="add-icon">+</div>
          <p>Добавить персонажа</p>
        </div>

        <input
          ref="uploadInput"
          type="file"
          accept="application/json"
          class="file-input-hidden"
          @change="handleCharacterUpload"
        />
        <div class="character-card add-character-card" @click="triggerCharacterUpload">
          <div class="add-icon">JSON</div>
          <p>Загрузить персонажа</p>
        </div>

        <div 
          v-for="character in characters" 
          :key="character.id" 
          class="character-card"
          @click="openCharacterSheet(character)"
        >
          <h3>{{ character.name }}</h3>
          <p class="character-system">Система: {{ character.system }}</p>
          <div class="character-actions">
            <button class="btn-edit" @click.stop="editCharacter(character)">Редактировать</button>
            <button class="btn-download" @click.stop="downloadCharacter(character)">Скачать</button>
            <button class="btn-delete" @click.stop="deleteCharacter(character.id)">Удалить</button>
          </div>
        </div>
        
      </div>
    </div>

    <div v-if="showAddModal" class="modal-overlay" @click="showAddModal = false">
      <div class="modal-content" @click.stop>
        <button class="close-btn" @click="showAddModal = false">×</button>
        <h2>Создать нового персонажа</h2>
        <form @submit.prevent="createCharacter">
          <div class="form-group">
            <label>Имя персонажа:</label>
            <input 
              v-model="newCharacter.name" 
              placeholder="Введите имя персонажа"
              class="form-input"
              required
            />
          </div>
          
          <div class="form-group">
            <label>Шаблон:</label>
            <select v-model="newCharacter.templateId" class="form-select" required>
              <option value="">Выберите шаблон</option>
              <option 
                v-for="template in availableTemplates" 
                :key="template.id" 
                :value="template.id"
              >
                {{ template.name }}
              </option>
            </select>
            <p class="template-description" v-if="selectedTemplateDescription">
              {{ selectedTemplateDescription }}
            </p>
          </div>
          
          <div class="form-actions">
            <button type="submit" class="btn-primary">Создать персонажа</button>
            <button type="button" class="btn-secondary" @click="showAddModal = false">Отмена</button>
          </div>
        </form>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue';
import { useRouter } from 'vue-router';
import NavigationBar from '../components/NavigationBar.vue';
import api from '../services/api';
import { useAuthStore } from '../stores/authStore';
import { decodeUserIdFromToken } from '../utils/auth';
import { useCharacterImportStore } from '../stores/characterImportStore';
import type { TemplateResponse } from '../types/template';
import type { CharacterSheetExportModel, CharacterSheetResponse } from '../types/character';

interface TemplateSummary {
  id: number;
  name: string;
  description: string;
  system: string;
}

interface CharacterSummary {
  id: number;
  name: string;
  templateId: number;
  templateName: string;
  system: string;
}

const router = useRouter();
const auth = useAuthStore();
const importStore = useCharacterImportStore();

const ownerId = ref<number | null>(null);
const showAddModal = ref(false);

const loadingTemplates = ref(false);
const templatesError = ref('');
const statusMessage = ref('');
const statusError = ref('');

const uploadInput = ref<HTMLInputElement | null>(null);

const newCharacter = reactive({
  name: '',
  templateId: 0
});

const availableTemplates = ref<TemplateSummary[]>([]);
const characters = ref<CharacterSummary[]>([]);

const selectedTemplateDescription = computed(() => {
  if (!newCharacter.templateId) {
    return '';
  }
  const template = availableTemplates.value.find(t => t.id === newCharacter.templateId);
  return template?.description || '';
});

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

function mapTemplateResponse(item: TemplateResponse): TemplateSummary {
  const rawSystem = (item as unknown as Record<string, unknown>).system;
  const fallbackSystem = item.title || 'Не указана';
  const system = typeof rawSystem === 'string' && rawSystem.trim() ? rawSystem : fallbackSystem;

  return {
    id: item.id,
    name: item.title,
    description: item.description ?? 'Без описания',
    system
  };
}

async function loadTemplates() {
  loadingTemplates.value = true;
  templatesError.value = '';

  try {
    const { data } = await api.get('/templates');
    const templatesData = data as TemplateResponse[];
    availableTemplates.value = templatesData.map(mapTemplateResponse);
  } catch (error) {
    console.error('Ошибка загрузки шаблонов', error);
    templatesError.value = 'Не удалось загрузить шаблоны';
  } finally {
    loadingTemplates.value = false;
  }
}

async function loadCharacters() {
  statusError.value = '';

  if (ownerId.value == null) {
    characters.value = [];
    return;
  }

  try {
    const { data } = await api.get('/characters', {
      params: { ownerId: ownerId.value }
    });
    const list = data as CharacterSheetResponse[];
    characters.value = list.map(item => ({
      id: item.id,
      name: item.title || 'Без названия',
      templateId: item.templateId ?? 0,
      templateName: item.templateName || 'Неизвестный шаблон',
      system: item.system && item.system.trim()
        ? item.system
        : item.templateName || 'Неизвестный шаблон'
    }));
  } catch (error: any) {
    console.error('Ошибка загрузки персонажей', error);
    statusError.value = error?.response?.data || 'Не удалось загрузить персонажей';
  }
}

const createCharacter = () => {
  statusMessage.value = '';
  statusError.value = '';

  if (!newCharacter.name.trim() || !newCharacter.templateId) {
    statusError.value = 'Заполните все обязательные поля';
    return;
  }

  const template = availableTemplates.value.find(t => t.id === newCharacter.templateId);

  router.push({
    name: 'CharacterSheet',
    params: {
      templateId: String(newCharacter.templateId),
      characterId: 'new'
    },
    query: {
      name: newCharacter.name.trim(),
      system: template?.system || template?.name || '',
      templateName: template?.name || ''
    }
  });

  newCharacter.name = '';
  newCharacter.templateId = 0;
  showAddModal.value = false;
};

const openCharacterSheet = (character: CharacterSummary) => {
  router.push({
    name: 'CharacterSheet',
    params: {
      templateId: String(character.templateId || 0),
      characterId: String(character.id)
    }
  });
};

const editCharacter = (character: CharacterSummary) => {
  openCharacterSheet(character);
};

const deleteCharacter = async (characterId: number) => {
  if (!confirm('Вы уверены, что хотите удалить этого персонажа?')) {
    return;
  }

  statusMessage.value = '';
  statusError.value = '';

  try {
    await api.delete(`/characters/${characterId}`);
    statusMessage.value = 'Персонаж удален';
    await loadCharacters();
    setTimeout(() => (statusMessage.value = ''), 3000);
  } catch (error: any) {
    console.error('Ошибка удаления персонажа', error);
    statusError.value = error.response?.data || 'Не удалось удалить персонажа';
  }
};

const downloadCharacter = async (character: CharacterSummary) => {
  try {
    const response = await api.get(`/characters/${character.id}/export`, {
      responseType: 'blob'
    });
    const blob = response.data as Blob;
    const url = window.URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.download = `${character.name || 'character'}.json`;
    link.click();
    window.URL.revokeObjectURL(url);
  } catch (error) {
    console.error('Ошибка выгрузки персонажа', error);
    statusError.value = 'Не удалось скачать персонажа';
  }
};

const triggerCharacterUpload = () => {
  uploadInput.value?.click();
};

function coerceNumber(value: unknown, fallback = NaN): number {
  if (typeof value === 'number') {
    return Number.isFinite(value) ? value : fallback;
  }
  if (typeof value === 'string') {
    const parsed = Number(value);
    return Number.isFinite(parsed) ? parsed : fallback;
  }
  return fallback;
}

function coerceNullableNumber(value: unknown): number | null {
  const parsed = coerceNumber(value);
  return Number.isFinite(parsed) ? parsed : null;
}

function coerceString(value: unknown): string {
  if (typeof value === 'string') {
    return value;
  }
  if (value == null) {
    return '';
  }
  return String(value);
}

function cloneFields(fields: unknown): Record<string, unknown> {
  if (!fields || typeof fields !== 'object') {
    return {};
  }
  return JSON.parse(JSON.stringify(fields)) as Record<string, unknown>;
}

function normalizeCharacterExport(raw: any): CharacterSheetExportModel | null {
  if (!raw) {
    return null;
  }

  const fieldsSource = raw.fields ?? raw.Fields;
  if (typeof fieldsSource !== 'object' || fieldsSource === null) {
    return null;
  }

  const templateId = coerceNullableNumber(raw.templateId ?? raw.TemplateId);

  return {
    id: coerceNumber(raw.id ?? raw.Id, 0),
    title: coerceString(raw.title ?? raw.Title) || 'Импортированный персонаж',
    templateId,
    templateName: coerceString(raw.templateName ?? raw.TemplateName) || null,
    ownerId: coerceNullableNumber(raw.ownerId ?? raw.OwnerId),
    ownerName: coerceString(raw.ownerName ?? raw.OwnerName) || null,
    system: coerceString(raw.system ?? raw.System) || null,
    createdAt: coerceString(raw.createdAt ?? raw.CreatedAt) || null,
    updatedAt: coerceString(raw.updatedAt ?? raw.UpdatedAt) || null,
    fields: cloneFields(fieldsSource)
  };
}

const handleCharacterUpload = async (event: Event) => {
  const input = event.target as HTMLInputElement;
  const file = input?.files?.[0];
  if (!file) {
    return;
  }

  statusError.value = '';

  try {
    const text = await file.text();
    const parsed = JSON.parse(text);
    const normalized = normalizeCharacterExport(parsed);

    if (!normalized) {
      throw new Error('Invalid character payload');
    }

    importStore.setCharacter(normalized);

    router.push({
      name: 'CharacterSheet',
      params: {
        templateId: String(normalized.templateId ?? 0),
        characterId: 'new'
      },
      query: {
        import: 'json'
      }
    });
  } catch (error) {
    console.error('Ошибка загрузки персонажа из файла', error);
    statusError.value = 'Не удалось загрузить персонажа из файла';
  } finally {
    if (input) {
      input.value = '';
    }
  }
};

onMounted(async () => {
  ownerId.value = resolveCurrentUserId();
  await loadTemplates();
  if (ownerId.value == null) {
    templatesError.value = 'Не удалось определить пользователя';
    return;
  }
  await loadCharacters();
});
</script>

<style scoped>
.character-creator-container {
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

.characters-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(280px, 1fr));
  gap: 1.5rem;
  max-width: 1200px;
  margin: 0 auto;
}

.character-card {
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
  overflow: hidden;
}

.character-card:hover {
  transform: translateY(-3px);
  box-shadow: 0 4px 8px rgba(0, 0, 0, 0.15);
}

.character-card h3 {
  color: #2C1810;
  margin-bottom: 0.5rem;
  font-size: 1.2rem;
  line-height: 1.3;
}

.character-system {
  color: #8B4513;
  font-weight: bold;
  font-size: 0.9rem;
  margin-bottom: 0.3rem;
}

.character-template {
  color: #5a4638;
  font-size: 0.9rem;
  margin-bottom: 0.3rem;
}

.character-actions {
  display: flex;
  flex-direction: column;
  gap: 0.5rem;
}

.btn-edit {
  background: #8B4513;
  color: white;
  border: none;
  padding: 8px 12px;
  border-radius: 4px;
  cursor: pointer;
  font-family: 'Kelly Slab';
  font-size: 0.8rem;
  transition: background 0.3s;
  flex: 1;
  min-width: 0;
}

.btn-edit:hover {
  background: #A0522D;
}

.btn-download {
  background: #8B4513;
  color: white;
  border: none;
  padding: 8px 12px;
  border-radius: 4px;
  cursor: pointer;
  font-family: 'Kelly Slab';
  font-size: 0.8rem;
  transition: background 0.3s;
  flex: 1;
  min-width: 0;
}

.btn-download:hover {
  background: #A0522D;
}

.btn-delete {
  background: #dc3545;
  color: white;
  border: none;
  padding: 8px 12px;
  border-radius: 4px;
  cursor: pointer;
  font-family: 'Kelly Slab';
  font-size: 0.8rem;
  transition: background 0.3s;
  flex: 1;
  min-width: 0;
}

.btn-delete:hover {
  background: #c82333;
}


.add-character-card {
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  border: 2px dashed #8B4513;
  background: transparent;
  min-height: 140px;
  padding: 1rem;
}

.add-icon {
  font-size: 2rem;
  color: #8B4513;
  margin-bottom: 0.5rem;
}

.add-character-card p {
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
.form-select {
  width: 100%;
  padding: 10px;
  border: 1px solid #ddd;
  border-radius: 6px;
  font-size: 0.9rem;
  font-family: 'Kelly Slab';
  box-sizing: border-box;
}

.form-input:focus,
.form-select:focus {
  border-color: #8B4513;
  outline: none;
}

.template-description {
  margin-top: 0.5rem;
  font-size: 0.8rem;
  color: #666;
  font-style: italic;
}

.form-actions {
  display: flex;
  gap: 0.8rem;
  justify-content: center;
  flex-wrap: wrap;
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
  flex: 1 1 30%;
  min-width: 0;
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
  flex: 1 1 30%;
  min-width: 0;
  flex: 1;
}

@media (max-width: 768px) {
  .characters-grid {
    grid-template-columns: repeat(auto-fill, minmax(250px, 1fr));
    gap: 1rem;
  }
  
  .character-card {
    padding: 1rem;
    min-height: 120px;
  }
  
  .character-card h3 {
    font-size: 1.1rem;
  }
  
  .character-system,
  .character-template {
    font-size: 0.8rem;
  }
  
  .character-actions {
    flex-direction: column;
    gap: 0.3rem;
  }
  
  .btn-edit,
  .btn-download,
  .btn-delete {
    padding: 5px 10px;
    font-size: 0.75rem;
    flex: 1 1 100%;
  }
  
  .form-actions {
    flex-direction: column;
  }
}

@media (max-width: 480px) {
  .characters-grid {
    grid-template-columns: 1fr;
  }
  
  .header h1 {
    font-size: 1.7rem;
  }
  
  .header p {
    font-size: 1rem;
  }
}

.file-input-hidden {
  display: none;
}
</style>
