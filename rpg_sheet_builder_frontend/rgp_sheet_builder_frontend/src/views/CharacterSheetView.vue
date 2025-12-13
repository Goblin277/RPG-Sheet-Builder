<template>
  <div>
    <NavigationBar />
    <div class="character-sheet-container">
      <div class="header">
        <h1>{{ characterName || 'Новый персонаж' }}</h1>
        <p>Заполнение листа персонажа по шаблону: {{ templateName }}</p>
        <p class="system-info">Система: {{ displaySystem }}</p>
        
        <div class="character-info">
          <div class="info-item">
            <label>Имя персонажа:</label>
            <input 
              v-model="characterName" 
              placeholder="Введите имя персонажа"
              class="character-name-input"
            />
          </div>
        </div>
      </div>

      <div class="sheet-actions">
        <button class="btn btn-primary" @click="saveCharacter">
          {{ saving ? 'Сохранение...' : 'Сохранить персонажа' }}
        </button>
        <button class="btn btn-secondary" @click="printSheet">Печать</button>
        <button
          class="btn btn-toggle"
          :class="{ inactive: !bordersVisible }"
          type="button"
          @click="toggleBorders"
        >
          {{ bordersVisible ? 'Скрыть границы' : 'Показать границы' }}
        </button>
        <button class="btn" @click="goBack">Назад к списку</button>
      </div>

      <p v-if="saveMessage" class="status success">{{ saveMessage }}</p>
      <p v-if="saveError" class="status error">{{ saveError }}</p>

      <div class="character-sheet">
        <div :class="['a4-sheet', { borderless: !bordersVisible }]">
          <div class="sheet-grid"></div>
          
          <div
            v-for="element in sheetElements"
            :key="element.id"
            class="sheet-element"
            :style="{
              left: element.x + 'px',
              top: element.y + 'px',
              width: element.width + 'px',
              height: element.height + 'px'
            }"
          >
            <div v-if="element.type === 'header'" class="element-header">
              <h3 :style="getFontStyles(element)">
                {{ element.properties.text || 'Заголовок' }}
              </h3>
            </div>

            <div v-else-if="element.type === 'text'" class="element-text">
              <div 
                class="text-field-wrapper"
                :class="{ 'multiline-mode': element.properties.multiline }"
              >
                <label 
                  :style="{ 
                    fontSize: (element.properties.fontSize || 14) + 'px',
                    fontFamily: element.properties.fontFamily || 'inherit',
                    fontWeight: element.properties.bold ? 'bold' : 'normal'
                  }"
                  class="text-label"
                  :class="{ 'multiline-label': element.properties.multiline }"
                >
                  {{ element.properties.label || 'Текстовое поле' }}
                </label>
                <textarea
                  v-if="element.properties.multiline"
                  v-model="characterData[element.id]"
                  :placeholder="element.properties.placeholder || 'Введите текст...'"
                  :maxlength="element.properties.maxLength"
                  :style="{ 
                    fontSize: (element.properties.fontSize || 14) + 'px',
                    fontFamily: element.properties.fontFamily || 'inherit',
                    fontWeight: element.properties.bold ? 'bold' : 'normal'
                  }"
                  :class="{ 'empty': !characterData[element.id] }"
                  class="text-textarea"
                ></textarea>
                <input
                  v-else
                  v-model="characterData[element.id]"
                  type="text"
                  :placeholder="element.properties.placeholder || 'Введите текст...'"
                  :maxlength="element.properties.maxLength"
                  :style="{ 
                    height: element.properties.multiline ? '60px' : 'auto',
                    fontSize: (element.properties.fontSize || 14) + 'px',
                    fontFamily: element.properties.fontFamily || 'inherit',
                    fontWeight: element.properties.bold ? 'bold' : 'normal'
                  }"
                  :class="{ 'empty': !characterData[element.id] }"
                  class="text-input"
                />
              </div>
            </div>

            <div v-else-if="element.type === 'image'" class="element-image">
              <div class="image-upload-area">
                <input
                  type="file"
                  :ref="el => setImageInputRef(element.id, el)"
                  accept="image/*"
                  @change="handleImageUpload(element.id, $event)"
                  class="image-input"
                />
                <div v-if="characterData[element.id]" class="image-preview">
                  <img :src="characterData[element.id]" alt="Preview" />
                  <button class="remove-image" @click="removeImage(element.id)">×</button>
                </div>
                <div v-else class="image-placeholder print-empty" :style="getFontStyles(element)">
                  <span class="print-hidden">📷 {{ element.properties.label || 'Загрузить изображение' }}</span>
                </div>
              </div>
            </div>

            <div v-else-if="element.type === 'table'" class="element-table">
              <div
                class="table-grid"
                :style="{
                  gridTemplateColumns: `repeat(${element.properties.columns || 2}, 1fr)`,
                  gridTemplateRows: `repeat(${element.properties.rows || 2}, 1fr)`
                }"
              >
                <div
                  v-for="cell in getTableCells(element)"
                  :key="cell.id"
                  class="table-cell"
                >
                  <input
                    v-model="characterData[cell.id]"
                    type="text"
                    :placeholder="cell.placeholder"
                    class="table-input"
                    :style="getFontStyles(element)"
                    :class="{ 'empty': !characterData[cell.id] }"
                  />
                </div>
              </div>
            </div>

            <div v-else-if="element.type === 'checkbox'" class="element-checkbox">
              <label :style="getFontStyles(element)">
                <input
                  v-model="characterData[element.id]"
                  type="checkbox"
                  :checked="element.properties.checked"
                />
                {{ element.properties.label || 'Флажок' }}
              </label>
            </div>

            <div v-else-if="element.type === 'radio'" class="element-radio">
              <span class="radio-label" :style="getFontStyles(element)">
                {{ element.properties.label || 'Переключатель' }}
              </span>
              <div class="radio-options">
                <label
                  v-for="(option, index) in element.properties.options || ['Вариант 1', 'Вариант 2']"
                  :key="index"
                  :style="getFontStyles(element)"
                >
                  <input
                    v-model="characterData[element.id]"
                    type="radio"
                    :value="option"
                    :name="'radio-' + element.id"
                  />
                  {{ option }}
                </label>
              </div>
            </div>

            <div v-else-if="element.type === 'select'" class="element-select">
              <label :style="getFontStyles(element)">
                {{ element.properties.label || 'Выпадающий список' }}
              </label>
              <select 
                v-model="characterData[element.id]"
                :style="getFontStyles(element)"
              >
                <option value="">Выберите вариант</option>
                <option
                  v-for="(option, index) in element.properties.options || ['Вариант 1', 'Вариант 2']"
                  :key="index"
                  :value="option"
                >
                  {{ option }}
                </option>
              </select>
            </div>

            <div v-else-if="element.type === 'slider'" class="element-slider">
              <span class="slider-label" :style="getFontStyles(element)">
                {{ element.properties.label || 'Слайдер' }}
              </span>
              <div class="slider-controls">
                <button 
                  class="slider-btn" 
                  @click="decrementSlider(element.id)"
                  :disabled="getSliderValue(element.id) <= 0"
                >-</button>
                
                <div class="slider-dots">
                  <span
                    v-for="dot in (element.properties.max || 10)"
                    :key="dot"
                    :class="{
                      filled: dot <= getSliderValue(element.id),
                      active: dot === getSliderValue(element.id)
                    }"
                    @click="setSliderValue(element.id, dot)"
                  >
                    <template v-if="dot <= getSliderValue(element.id)">●</template>
                    <template v-else>○</template>
                  </span>
                </div>
                
                <button 
                  class="slider-btn" 
                  @click="incrementSlider(element.id)"
                  :disabled="getSliderValue(element.id) >= (element.properties.max || 10)"
                >+</button>
              </div>
              <div class="slider-value" :style="getFontStyles(element)">
                Текущее значение: {{ getSliderValue(element.id) }}/{{ element.properties.max || 10 }}
              </div>
            </div>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed, ref, reactive, onMounted, onUnmounted } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import api from '../services/api';
import { useAuthStore } from '../stores/authStore';
import { useCharacterImportStore } from '../stores/characterImportStore';
import { decodeUserIdFromToken } from '../utils/auth';
import type { CharacterSheetResponse } from '../types/character';

interface SheetElement {
  id: number;
  type: string;
  x: number;
  y: number;
  width: number;
  height: number;
  properties: Record<string, any>;
}

interface TableCell {
  id: string;
  placeholder: string;
}

const route = useRoute();
const router = useRouter();
const auth = useAuthStore();
const importStore = useCharacterImportStore();

const templateId = ref<number>(Number(route.params.templateId) || 0);
const characterId = ref<number>(Number(route.params.characterId) || 0);
const templateName = ref('Шаблон персонажа');
const characterName = ref('Новый персонаж');
const characterSystem = ref('');
const ownerId = ref<number | null>(null);

const sheetElements = ref<SheetElement[]>([]);
const characterData = reactive<Record<string, any>>({});
const imageInputs = ref<Record<number, HTMLInputElement>>({});

const saving = ref(false);
const saveMessage = ref('');
const saveError = ref('');
const bordersVisible = ref(true);
const MAX_IMAGE_SIZE_KB = 5000;
const MIN_IMAGE_SIZE_KB = 100;
const displaySystem = computed(() => {
  const system = characterSystem.value?.trim();
  if (system) {
    return system;
  }
  return templateName.value || 'Не указана';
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

function resetCharacterData(source: Record<string, unknown> | null | undefined) {
  Object.keys(characterData).forEach(key => {
    delete characterData[key];
  });

  if (!source || typeof source !== 'object') {
    return;
  }

  Object.keys(source).forEach(key => {
  const value = source[key];
    characterData[key] = value;
  });
}

function buildSheetDataPayload(): Record<string, unknown> {
  return JSON.parse(JSON.stringify(characterData)) as Record<string, unknown>;
}

function setImageInputRef(elementId: number, el: any) {
  if (el && el instanceof HTMLInputElement) {
    imageInputs.value[elementId] = el;
  }
}

function handleResize() {
  sheetElements.value.forEach(element => {
    if (element.type === 'image' && characterData[element.id]) {
      resizeImageIfNeeded(element.id);
    }
  });
}

async function loadTemplateAndCharacter() {
  try {
    resetCharacterData({});

    if (!characterId.value) {
      const queryName = typeof route.query.name === 'string' ? route.query.name : '';
      if (queryName) {
        characterName.value = queryName;
      }

      const queryTemplateName = typeof route.query.templateName === 'string' ? route.query.templateName : '';
      if (queryTemplateName) {
        templateName.value = queryTemplateName;
      }

      const querySystem = typeof route.query.system === 'string' ? route.query.system : '';
      if (querySystem) {
        characterSystem.value = querySystem.trim();
      }

      if (route.query.import === 'json') {
        const imported = importStore.character;
        if (imported) {
          characterName.value = imported.title || characterName.value;
          characterSystem.value = imported.system?.trim() || characterSystem.value;
          templateName.value = imported.templateName || templateName.value;
          templateId.value = imported.templateId ?? templateId.value;
          resetCharacterData(imported.fields);
        }
        importStore.clear();
      } else {
        importStore.clear();
      }
    }

    if (characterId.value) {
      const characterResponse = await api.get(`/characters/${characterId.value}`);
      const character = characterResponse.data as CharacterSheetResponse;
      characterName.value = character.title || characterName.value;
      if (typeof character.system === 'string' && character.system.trim()) {
        characterSystem.value = character.system.trim();
      }
      templateName.value = character.templateName || templateName.value;
      templateId.value = character.templateId ?? templateId.value;
      ownerId.value = character.ownerId ?? ownerId.value;

      const rawSheet = character.sheetData as unknown;
      let parsedSheet: Record<string, unknown> | null = null;
      if (typeof rawSheet === 'string') {
        try {
          parsedSheet = JSON.parse(rawSheet) as Record<string, unknown>;
        } catch {
          parsedSheet = null;
        }
      } else if (rawSheet && typeof rawSheet === 'object') {
        parsedSheet = rawSheet as Record<string, unknown>;
      }

      resetCharacterData(parsedSheet ?? {});
    }

    if (templateId.value) {
      const templateResponse = await api.get(`/templates/${templateId.value}`);
      const template = templateResponse.data;
      templateName.value = template.title || templateName.value;

      if (!characterSystem.value.trim()) {
        const templateSystem = typeof template.system === 'string' ? template.system.trim() : '';
        if (templateSystem) {
          characterSystem.value = templateSystem;
        } else {
          characterSystem.value = templateName.value;
        }
      }

      sheetElements.value = (template.elements || []).map((element: any) => ({
        id: element.id,
        type: getElementType(element.elementTypeId),
        x: element.x || 0,
        y: element.y || 0,
        width: element.width || 100,
        height: element.height || 40,
        properties: parseProperties(element.properties)
      }));
    } else {
      sheetElements.value = [];
    }

    initializeDefaultValues();

    if (!characterSystem.value.trim()) {
      characterSystem.value = templateName.value;
    }

    
  setTimeout(() => {
      sheetElements.value.forEach(element => {
        if (element.type === 'image' && characterData[element.id]) {
          resizeImageIfNeeded(element.id);
        }
      });
    }, 500); 
  } catch (error) {
    console.error('Ошибка загрузки:', error);
    saveError.value = 'Не удалось загрузить шаблон или данные персонажа';
  }
}

function getElementType(elementTypeId: number): string {
  const typeMap: Record<number, string> = {
    1: 'header',
    2: 'text',
    3: 'image',
    4: 'table',
    5: 'checkbox',
    6: 'radio',
    7: 'select',
    8: 'slider'
  };
  return typeMap[elementTypeId] || 'text';
}

function parseProperties(properties: any): Record<string, any> {
  if (!properties) return {};
  if (typeof properties === 'string') {
    try {
      return JSON.parse(properties);
    } catch {
      return {};
    }
  }
  return properties;
}

function initializeDefaultValues() {
  sheetElements.value.forEach(element => {
    const elementId = String(element.id);

    const hasValue = Object.prototype.hasOwnProperty.call(characterData, elementId);
    if (!hasValue) {
      switch (element.type) {
        case 'checkbox':
          characterData[elementId] = Boolean(element.properties.checked);
          break;
        case 'radio':
          characterData[elementId] = element.properties.options?.[0] || '';
          break;
        case 'select':
          characterData[elementId] = '';
          break;
        case 'slider':
          characterData[elementId] = Number(element.properties.defaultValue) || 0;
          break;
        default:
          characterData[elementId] = '';
      }
      return;
    }

    if (element.type === 'checkbox') {
      characterData[elementId] = Boolean(characterData[elementId]);
    } else if (element.type === 'slider') {
      characterData[elementId] = Number(characterData[elementId]) || 0;
    }
  });
}

function getTableCells(element: SheetElement): TableCell[] {
  const rows = element.properties.rows || 2;
  const columns = element.properties.columns || 2;
  const cells: TableCell[] = [];
  
  for (let row = 1; row <= rows; row++) {
    for (let col = 1; col <= columns; col++) {
      cells.push({
        id: `${element.id}-${row}-${col}`,
        placeholder: `Ячейка ${row}-${col}`
      });
    }
  }
  
  return cells;
}

function resolveImageMaxSizeKb(element: SheetElement | undefined): number {
  if (!element) {
    return MAX_IMAGE_SIZE_KB;
  }

  const raw = element.properties?.maxSize;
  const parsed = typeof raw === 'string' ? Number(raw) : Number(raw);

  if (Number.isFinite(parsed) && parsed > 0) {
    return Math.min(Math.max(Math.round(parsed), MIN_IMAGE_SIZE_KB), MAX_IMAGE_SIZE_KB);
  }

  return MAX_IMAGE_SIZE_KB;
}

function handleImageUpload(elementId: number, event: Event) {
  const input = event.target as HTMLInputElement;
  const file = input.files?.[0];

  const element = sheetElements.value.find(el => el.id === elementId);
  const maxSizeKb = resolveImageMaxSizeKb(element);
  const maxSizeBytes = maxSizeKb * 1024;
  
  if (!file) {
    return;
  }

  if (file.size > maxSizeBytes) {
    saveError.value = `Изображение превышает допустимый размер ${maxSizeKb} КБ`;
    if (input) {
      input.value = '';
    }
    return;
  }

  saveError.value = '';

  const img = new Image();
  const reader = new FileReader();
  
  reader.onload = (e) => {
    const originalDataUrl = e.target?.result as string;
    
    img.onload = () => {
      const blockWidth = element?.width || 100;
      const blockHeight = element?.height || 100;
      
      const canvas = document.createElement('canvas');
      const ctx = canvas.getContext('2d');
      
      if (!ctx) {
        characterData[elementId] = originalDataUrl;
        return;
      }
      
      const imgRatio = img.width / img.height;
      const blockRatio = blockWidth / blockHeight;
      
      let finalWidth, finalHeight;
      
      if (imgRatio > blockRatio) {
        finalWidth = blockWidth - 10; 
        finalHeight = finalWidth / imgRatio;
      } else {
        finalHeight = blockHeight - 10; 
        finalWidth = finalHeight * imgRatio;
      }
      
      canvas.width = finalWidth;
      canvas.height = finalHeight;
      
      ctx.drawImage(img, 0, 0, finalWidth, finalHeight);

      const compressedDataUrl = canvas.toDataURL('image/jpeg', 0.8);
      characterData[elementId] = compressedDataUrl;
    };
    
    img.src = originalDataUrl;
  };
  
  reader.readAsDataURL(file);
}

function resizeImageIfNeeded(elementId: number) {
  const imgUrl = characterData[elementId];
  if (!imgUrl || !imgUrl.startsWith('data:image')) return;
  
  const element = sheetElements.value.find(el => el.id === elementId);
  if (!element) return;
  
  const img = new Image();
  img.onload = () => {
    const blockWidth = element.width - 16; 
    const blockHeight = element.height - 16;
    
    if (img.width <= blockWidth && img.height <= blockHeight) {
      return;
    }
    
    const canvas = document.createElement('canvas');
    const ctx = canvas.getContext('2d');
    
    if (!ctx) return;
    
    const imgRatio = img.width / img.height;
    const blockRatio = blockWidth / blockHeight;
    
    let finalWidth, finalHeight;
    
    if (imgRatio > blockRatio) {
      finalWidth = blockWidth;
      finalHeight = finalWidth / imgRatio;
    } else {
      finalHeight = blockHeight;
      finalWidth = finalHeight * imgRatio;
    }
    
    canvas.width = finalWidth;
    canvas.height = finalHeight;
    
    ctx.drawImage(img, 0, 0, finalWidth, finalHeight);
    const compressedDataUrl = canvas.toDataURL('image/jpeg', 0.8);
    characterData[elementId] = compressedDataUrl;
  };
  img.src = imgUrl;
}

function removeImage(elementId: number) {
  characterData[elementId] = '';
  const input = imageInputs.value[elementId];
  if (input) {
    input.value = '';
  }
}

function getSliderValue(elementId: number): number {
  return Number(characterData[elementId]) || 0;
}

function setSliderValue(elementId: number, value: number) {
  characterData[elementId] = value;
}

function incrementSlider(elementId: number) {
  const currentValue = getSliderValue(elementId);
  const element = sheetElements.value.find(el => el.id === elementId);
  const max = element?.properties.max || 10;
  if (currentValue < max) {
    characterData[elementId] = currentValue + 1;
  }
}

function decrementSlider(elementId: number) {
  const currentValue = getSliderValue(elementId);
  if (currentValue > 0) {
    characterData[elementId] = currentValue - 1;
  }
}

async function saveCharacter() {
  const trimmedName = characterName.value.trim();
  if (!trimmedName) {
    saveError.value = 'Введите имя персонажа';
    return;
  }

  if (!templateId.value) {
    saveError.value = 'Выберите шаблон перед сохранением';
    return;
  }

  const resolvedOwnerId = ownerId.value ?? resolveCurrentUserId();
  if (!resolvedOwnerId) {
    saveError.value = 'Не удалось определить пользователя';
    return;
  }

  characterName.value = trimmedName;

  saving.value = true;
  saveError.value = '';
  saveMessage.value = '';

  try {
    const resolvedSystem = characterSystem.value.trim() || templateName.value || null;

    const payload = {
      title: trimmedName,
      templateId: templateId.value,
      ownerId: resolvedOwnerId,
      system: resolvedSystem,
      sheetData: buildSheetDataPayload()
    };

    let responseData: CharacterSheetResponse;
    if (characterId.value) {
      const response = await api.put(`/characters/${characterId.value}`, payload) as { data: CharacterSheetResponse };
      responseData = response.data;
    } else {
      const response = await api.post('/characters', payload) as { data: CharacterSheetResponse };
      responseData = response.data;
      characterId.value = responseData.id;
    }

    characterName.value = responseData.title || trimmedName;
    const persistedSystem = typeof responseData.system === 'string' ? responseData.system.trim() : '';
    characterSystem.value = persistedSystem || characterSystem.value;
    ownerId.value = responseData.ownerId ?? resolvedOwnerId;
    templateId.value = responseData.templateId ?? templateId.value;
    templateName.value = responseData.templateName || templateName.value;

    if (!characterSystem.value.trim()) {
      characterSystem.value = templateName.value;
    }

    saveMessage.value = 'Персонаж успешно сохранен!';
    setTimeout(() => saveMessage.value = '', 3000);

  } catch (error: any) {
    console.error('Ошибка сохранения персонажа:', error);
    saveError.value = error.response?.data || 'Не удалось сохранить персонажа';
  } finally {
    saving.value = false;
  }
}

function printSheet() {
  window.print();
}

function goBack() {
  router.push('/character-creator');
}

function toggleBorders() {
  bordersVisible.value = !bordersVisible.value;
}

onMounted(async () => {
  window.addEventListener('resize', handleResize);
  ownerId.value = resolveCurrentUserId();
  await loadTemplateAndCharacter();
});

onUnmounted(() => {
  window.removeEventListener('resize', handleResize);
});

const getFontStyles = (element: SheetElement) => {
  return {
    fontSize: (element.properties.fontSize || 14) + 'px',
    fontFamily: element.properties.fontFamily || 'inherit',
    fontWeight: element.properties.bold ? 'bold' : 'normal'
  };
};
</script>

<style scoped>
.character-sheet-container {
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
  margin-bottom: 0.5rem;
}

.system-info {
  font-size: 1rem;
  color: #8B4513;
  font-weight: bold;
  margin-bottom: 1.5rem;
}

.character-info {
  display: flex;
  justify-content: center;
  gap: 2rem;
  flex-wrap: wrap;
  margin-bottom: 1rem;
}

.info-item {
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: 0.5rem;
}

.info-item label {
  font-weight: bold;
  color: #2C1810;
  font-size: 0.9rem;
}

.character-name-input {
  padding: 8px 12px;
  border: 1px solid #ddd;
  border-radius: 6px;
  font-family: 'Kelly Slab';
  font-size: 0.9rem;
  text-align: center;
  width: 200px;
}

.sheet-actions {
  display: flex;
  justify-content: center;
  gap: 1rem;
  margin-bottom: 2rem;
  flex-wrap: wrap;
}

.btn {
  padding: 10px 20px;
  border: none;
  border-radius: 6px;
  cursor: pointer;
  font-family: 'Kelly Slab';
  font-size: 0.9rem;
  transition: background-color 0.3s;
}

.btn-primary {
  background: #8B4513;
  color: white;
}

.btn-primary:hover {
  background: #A0522D;
}

.btn-secondary {
  background: #5a189a;
  color: white;
}

.btn-secondary:hover {
  background: #7b2cbf;
}

.btn-toggle {
  background: #2C1810;
  color: white;
}

.btn-toggle:hover {
  background: #3c281b;
}

.btn-toggle.inactive {
  background: #6c757d;
}

.btn-toggle.inactive:hover {
  background: #5a6268;
}

.btn:disabled {
  opacity: 0.6;
  cursor: not-allowed;
}

.status {
  text-align: center;
  margin: 1rem auto;
  max-width: 600px;
  font-size: 0.95rem;
}

.status.success {
  color: #2E7D32;
}

.status.error {
  color: #C62828;
}

.character-sheet {
  display: flex;
  justify-content: center;
  padding: 2rem 0;
}

.a4-sheet {
  position: relative;
  width: 794px;
  height: 1123px;
  background: white;
  box-shadow: 0 8px 24px rgba(0, 0, 0, 0.1);
  margin: 0 auto;
}

.sheet-grid {
  position: absolute;
  inset: 0;
  background-image:
    linear-gradient(rgba(0, 0, 0, 0.05) 1px, transparent 1px),
    linear-gradient(90deg, rgba(0, 0, 0, 0.05) 1px, transparent 1px);
  background-size: 20px 20px;
  pointer-events: none;
}

.sheet-element {
  position: absolute;
  border: 1px solid #8B4513;
  border-radius: 6px;
  background: rgb(255, 255, 255);
  min-width: 50px;
  min-height: 30px;
  padding: 8px;
  box-sizing: border-box;
}

.a4-sheet.borderless .sheet-element {
  border-color: transparent;
}

.element-header h3 {
  margin: 0;
  color: #2C1810;
  font-size: 1.1rem;
  text-align: left;
}

.element-text {
  display: flex;
  align-items: flex-start;
  width: 100%;
  height: 100%;
}

.text-field-wrapper {
  display: flex;
  align-items: center;
  gap: 10px;
  width: 100%;
  height: 100%;
}

.text-field-wrapper.multiline-mode {
  display: flex;
  flex-direction: column;
  gap: 6px;
  width: 100%;
  height: 100%;
  box-sizing: border-box;
}

.text-field-wrapper:not(.multiline-mode) {
  display: flex;
  align-items: center;
  gap: 10px;
  width: 100%;
  height: 100%;
}

.text-label.multiline-label {
  display: block;
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
  width: 100%;
  text-align: left;
  font-weight: bold;
  color: #2C1810;
  font-size: 0.85rem;
}

.text-textarea {
  width: 100%;
  flex: 1;
  min-height: 60px;
  padding: 6px;
  border: 1px solid #ddd;
  border-radius: 4px;
  font-family: 'Kelly Slab', cursive;
  font-size: 0.8rem;
  resize: vertical;
  box-sizing: border-box;
}

.text-input {
  flex: 1;
  min-width: 0;
  padding: 6px;
  border: 1px solid #ddd;
  border-radius: 4px;
  font-family: 'Kelly Slab', cursive;
  font-size: 0.8rem;
  width: 100%;
  box-sizing: border-box;
}

.element-text {
  display: flex;
  width: 100%;
  height: 100%;
}

.element-text label.text-label {
  font-weight: bold;
  color: #2C1810;
  font-size: 0.85rem;
  white-space: nowrap;
  flex-shrink: 0;
}

.element-text input.text-input {
  flex: 1;
  min-width: 0;
  padding: 6px;
  border: 1px solid #ddd;
  border-radius: 4px;
  font-family: 'Kelly Slab';
  font-size: 0.8rem;
  height: 100%;
}

.element-text input.text-input.multiline {
  resize: vertical;
  min-height: 60px;
  height: auto;
}

.element-image .image-upload-area {
  width: 100%;
  height: calc(100% - 20px);
  position: relative;
  overflow: hidden;
}

.image-input {
  position: absolute;
  width: 100%;
  height: 100%;
  opacity: 0;
  cursor: pointer;
}

.image-placeholder {
  width: 98%;
  height: 100%;
  display: flex;
  align-items: center;
  justify-content: center;
  border: 2px dashed #8B4513;
  border-radius: 4px;
  background: #f8f4e9;
  color: #8B4513;
  font-size: 0.8rem;
}

.image-preview {
  position: relative;
  width: 100%;
  height: 100%;
  display: flex;
  align-items: center;
  justify-content: center;
  overflow: hidden;
}

.image-preview img {
  max-width: 100%;
  max-height: 100%;
  width: auto;
  height: auto;
  object-fit: contain;
}

.remove-image {
  position: absolute;
  top: 4px;
  right: 4px;
  background: #dc3545;
  color: white;
  border: none;
  border-radius: 50%;
  width: 20px;
  height: 20px;
  cursor: pointer;
  font-size: 0.7rem;
}

.element-table {
  width: 100%;
  height: 100%;
}

.table-grid {
  display: grid;
  gap: 1px;
  background: #ddd;
  border: 1px solid #ddd;
  height: 100%;
}

.table-cell {
  background: white;
  padding: 2px;
}

.table-input {
  width: 100%;
  height: 100%;
  border: none;
  padding: 4px;
  font-family: 'Kelly Slab';
  font-size: 0.7rem;
  box-sizing: border-box;
}

.element-checkbox label,
.element-radio label {
  display: flex;
  align-items: center;
  gap: 6px;
  font-size: 0.8rem;
  cursor: pointer;
}

.element-radio .radio-options {
  display: flex;
  flex-direction: column;
  gap: 4px;
  margin-top: 4px;
}

.element-slider {
  display: flex;
  flex-direction: column;
  gap: 8px;
}

.slider-controls {
  display: flex;
  align-items: center;
  gap: 8px;
}

.slider-btn {
  width: 24px;
  height: 24px;
  border: 1px solid #8B4513;
  background: white;
  color: #8B4513;
  border-radius: 4px;
  cursor: pointer;
  font-weight: bold;
}

.slider-btn:disabled {
  opacity: 0.5;
  cursor: not-allowed;
}

.slider-dots {
  display: flex;
  gap: 1px; 
  flex-wrap: wrap;
  align-items: center;
}

.slider-dots span {
  font-size: 1.5rem;
  cursor: pointer;
  transition: all 0.2s;
  color: #d8cbb4;
  width: 16px;
  height: 16px;
  display: flex;
  align-items: center;
  justify-content: center; 
  line-height: 1; 
  vertical-align: middle; 
}

.slider-dots span.filled {
  color: #8B4513;
  font-weight: bold;
}

.slider-dots span:not(.filled) {
  opacity: 0.6;
  font-size: 1.1rem; 
  margin-top: -1px;
}

.slider-value {
  font-size: 0.75rem;
  color: #666;
  text-align: center;
}

@media print {
  .character-sheet-container {
    background: white;
    padding: 0;
  }
  
  .header,
  .sheet-actions,
  .status {
    display: none;
  }
  
  .character-sheet {
    padding: 0;
  }
  
  .a4-sheet {
    box-shadow: none;
    width: 100%;
    height: auto;
  }
  
  .sheet-element {
    border: 1px solid #000;
  }

  .slider-btn {
    display: none !important;
  }
  
  .slider-value {
    display: none !important;
  }
  
  input::placeholder,
  textarea::placeholder,
  select:invalid,
  .empty::placeholder {
    color: transparent !important;
    opacity: 0 !important;
  }
  
  input:placeholder-shown,
  textarea:placeholder-shown {
    color: transparent !important;
  }

  .element-text input:not(:focus):placeholder-shown {
    color: transparent !important;
    background: white !important;
  }
  
  select.empty {
    color: black !important; 
  }
  
  select.empty option[value=""] {
    color: transparent !important;
  }

  input, select {
    border: 1px solid #000 !important;
    background: white !important;
    color: black !important; 
  }
  
  .element-text input:empty,
  .table-input:empty {
    content: " "; 
  }
  
  .element-image .image-placeholder {
    border: 2px dashed #000 !important;
    background: transparent !important;
    min-height: 140px;
    position: relative;
  }
  
  .element-image .image-placeholder::before {
    font-size: 24px;
    position: absolute;
    top: 50%;
    left: 50%;
    transform: translate(-50%, -50%);
  }
  
  .element-image .image-placeholder span {
    display: flex;
    justify-content: center;
  }
  
  .image-preview img {
    max-width: 100% !important;
    max-height: 100% !important;
    width: auto !important;
    height: auto !important;
    object-fit: contain !important;
    border: 1px solid #000;
  }
  
  .remove-image,
  .image-input {
    display: none !important;
  }
  
  .element-image .image-placeholder.print-empty {
    border: 2px dashed #000 !important;
    background: transparent !important;
    position: relative;
    width: 90% !important; 
    height: 90% !important; 
    margin: 5% auto !important; 
    display: flex;
    align-items: center;
    justify-content: center;
  }
  
  .element-image .image-placeholder.print-empty .print-hidden {
    display: none !important;
  }
  
  .element-image .image-placeholder.print-empty::before {
    display: none;
  }

  .image-preview img {
    border: 1px solid #000;
    min-width: 90% !important;
    min-height: 90% !important;
    margin: 5% auto !important;
  }

  input[placeholder]:empty:before,
  textarea[placeholder]:empty:before {
    content: "" !important;
  }

  .table-input:placeholder-shown {
    color: transparent !important;
  }

  input:not(:placeholder-shown),
  textarea:not(:placeholder-shown) {
    color: black !important;
  }
}

@media (max-width: 768px) {
  .character-sheet-container {
    padding: 10px;
  }
  
  .header h1 {
    font-size: 1.7rem;
  }
  
  .character-info {
    flex-direction: column;
    align-items: center;
    gap: 1rem;
  }
  
  .sheet-actions {
    flex-direction: column;
    align-items: center;
  }
  
  .a4-sheet {
    width: 100%;
    height: auto;
    min-height: 1123px;
    transform: scale(0.8);
    transform-origin: top center;
  }
}

@media print {
  .character-sheet-container {
    background: white;
    padding: 0;
  }
  
  .header,
  .sheet-actions,
  .status {
    display: none;
  }
  
  .character-sheet {
    padding: 0;
  }
  
  .a4-sheet {
    box-shadow: none;
    width: 100%;
    height: auto;
  }
  
  .sheet-element {
    border: 1px solid #000;
  }

  .slider-btn {
    display: none !important;
  }
  
  .slider-value {
    display: none !important;
  }
  
  .slider-dots span {
    color: #000 !important;
    font-size: 1.2rem !important;
  }
  
  .slider-dots span.filled {
    color: #000 !important;
    font-weight: bold !important;
  }
  
  .slider-dots span:not(.filled) {
    opacity: 0.3 !important;
  }

  input, select, button {
    border: 1px solid #000 !important;
    background: white !important;
  }
  
  .element-image .image-placeholder {
    border: 2px dashed #000 !important;
    background: transparent !important;
    min-height: 140px;
    position: relative;
  }
  
  .element-image .image-placeholder::before {
    font-size: 24px;
    position: absolute;
    top: 50%;
    left: 50%;
    transform: translate(-50%, -50%);
  }
  
  .element-image .image-placeholder span {
    display: flex;
    justify-content: center;
  }
  
  .image-preview img {
    border: 1px solid #000;
  }
  
  .remove-image,
  .image-input {
    display: none !important;
  }
  .element-image .image-placeholder.print-empty {
    border: 2px dashed #000 !important;
    background: transparent !important;
    position: relative;
    width: 90% !important; 
    height: 90% !important; 
    margin: 5% auto !important; 
    display: flex;
    align-items: center;
    justify-content: center;
  }
  
  .element-image .image-placeholder.print-empty .print-hidden {
    display: none !important;
  }
  
  .element-image .image-placeholder.print-empty::before {
    display: none;
  }

  .image-preview img {
    border: 1px solid #000;
    min-width: 90% !important;
    min-height: 90% !important;
    margin: 5% auto !important;
  }

  .remove-image,
  .image-input {
    display: none !important;
  }
}
</style>
