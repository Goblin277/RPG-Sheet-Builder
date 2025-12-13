<template>
  <div class="template-editor">
    <header class="editor-header">
      <div class="title-block">
        <h2>
          Конструктор шаблона: {{ templateName || 'Без названия' }}
          <span v-if="templateAuthorName" class="author-label">Автор - {{ templateAuthorName }}</span>
        </h2>
        <input
          v-model="templateName"
          class="template-name"
          placeholder="Название шаблона"
        />
        <textarea
          v-model="templateDescription"
          class="template-description"
          rows="2"
          placeholder="Описание шаблона"
        ></textarea>
        <div class="toggle-block">
          <button 
            class="btn btn-toggle" 
            :class="{ 'active': hideLabelsAndBorders }"
            @click="toggleLabels"
          >
            {{ hideLabelsAndBorders ? 'Показать названия блоков и границы' : 'Скрыть названия блоков и границы' }}
          </button>
        </div>
        <p v-if="saveMessage" class="status success">{{ saveMessage }}</p>
        <p v-if="saveError" class="status error">{{ saveError }}</p>
      </div>
      <div class="actions">
        <button class="btn btn-primary" :disabled="saving" @click="saveTemplate">
          {{ saving ? 'Сохраняем…' : 'Сохранить' }}
        </button>
        <button class="btn btn-secondary" :disabled="!placedElements.length" @click="previewTemplate">
          Предпросмотр
        </button>
        <button class="btn btn-secondary" :disabled="!lastJsonSnapshot" @click="downloadJson">
          Скачать JSON
        </button>
        <button class="btn" @click="goBack">Назад</button>
      </div>
    </header>

    <main class="editor-body">
      <section class="elements-panel">
        <h3>Элементы</h3>
        <div class="elements-list">
          <div
            v-for="element in availableElements"
            :key="element.id"
            class="element-card"
            draggable="true"
            @dragstart="onPaletteDragStart($event, element.id)"
          >
            <div class="element-icon">{{ element.icon }}</div>
            <span>{{ element.name }}</span>
          </div>
        </div>
      </section>

      <section class="canvas-panel">
        <div
          class="a4-canvas"
          @dragover.prevent
          @dragenter.prevent
          @drop="onCanvasDrop"
          @click="deselectElement"
        >
          <div class="print-margins">
            <div class="print-margin top"></div>
            <div class="print-margin right"></div>
            <div class="print-margin bottom"></div>
            <div class="print-margin left"></div>
          </div>
          
          <div class="canvas-grid"></div>

          <div
            v-for="element in placedElements"
            :key="element.id"
            class="canvas-element"
            :class="{
              active: selectedElement && selectedElement.id === element.id,
              'no-labels': hideLabelsAndBorders
            }"
            :style="{
              left: element.x + 'px',
              top: element.y + 'px',
              width: element.width + 'px',
              height: element.height + 'px'
            }"
            @mousedown="startDrag(element, $event)"
            @click.stop="selectElement(element)"
          >
            <div v-if="!hideLabelsAndBorders" class="element-header">
              <span>{{ element.name }}</span>
              <button class="remove" @click.stop="removeElement(element.id)">×</button>
            </div>
            <div class="element-body">
              <div v-if="element.type === 'header'" class="preview-header" :style="getHeaderStyles(element)">
                {{ element.properties.text || 'Заголовок' }}
              </div>

              <div v-else-if="element.type === 'text'" class="preview-text">
                <div 
                  class="text-preview-wrapper"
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
                    :placeholder="element.properties.placeholder || 'Введите текст…'"
                    :style="{ 
                      fontSize: (element.properties.fontSize || 14) + 'px',
                      fontFamily: element.properties.fontFamily || 'inherit',
                      fontWeight: element.properties.bold ? 'bold' : 'normal'
                    }"
                    disabled
                    class="text-preview-textarea"
                  ></textarea>
                  <input
                    v-else
                    type="text"
                    :placeholder="element.properties.placeholder || 'Введите текст…'"
                    :style="{ 
                      fontSize: (element.properties.fontSize || 14) + 'px',
                      fontFamily: element.properties.fontFamily || 'inherit',
                      fontWeight: element.properties.bold ? 'bold' : 'normal'
                    }"
                    disabled
                    class="text-preview-input"
                  />
                </div>
              </div>

              <div v-else-if="element.type === 'image'" class="preview-image">
                <div 
                  class="image-placeholder"
                  :style="getFontStyles(element)"
                >
                  <span>
                    📷 {{ element.properties.label || 'Изображение' }}
                  </span>
                </div>
              </div>

              <div v-else-if="element.type === 'table'" class="preview-table">
                <div
                  class="table-rows-container"
                  :style="{ 
                    height: '100%',
                    display: 'flex',
                    flexDirection: 'column'
                  }"
                >
                  <div
                    v-for="row in element.properties.rows || 2"
                    :key="'preview-row-' + row"
                    class="table-row"
                    :style="{ 
                      flex: '1 0 auto',
                      display: 'grid',
                      gridTemplateColumns: `repeat(${element.properties.columns || 2}, 1fr)`,
                      height: `${100 / (element.properties.rows || 2)}%`
                    }"
                  >
                    <div
                      v-for="col in element.properties.columns || 2"
                      :key="'preview-cell-' + row + '-' + col"
                      class="table-cell"
                    >
                      <input
                        type="text"
                        :placeholder="`Ячейка ${row}-${col}`"
                        disabled
                        class="table-input"
                        :style="getFontStyles(element)"
                      />
                    </div>
                  </div>
                </div>
              </div>

              <div v-else-if="element.type === 'checkbox'" class="preview-checkbox">
                <label :style="getFontStyles(element)">
                  <input type="checkbox" :checked="element.properties.checked" disabled />
                  {{ element.properties.label || 'Флажок' }}
                </label>
              </div>

              <div v-else-if="element.type === 'radio'" class="preview-radio">
                <span class="radio-label" :style="getFontStyles(element)">
                  {{ element.properties.label || 'Переключатель' }}
                </span>
                <div class="radio-options">
                  <label
                    v-for="(option, index) in element.properties.options || ['Вариант 1', 'Вариант 2']"
                    :key="index"
                    :style="getFontStyles(element)"
                  >
                    <input type="radio" :checked="index === element.properties.defaultIndex" disabled />
                    {{ option }}
                  </label>
                </div>
              </div>

              <div v-else-if="element.type === 'select'" class="preview-select">
                <label :style="getFontStyles(element)">
                  {{ element.properties.label || 'Выпадающий список' }}
                </label>
                <select 
                  disabled
                  :style="getFontStyles(element)"
                >
                  <option
                    v-for="(option, index) in element.properties.options || ['Вариант 1', 'Вариант 2']"
                    :key="index"
                  >
                    {{ option }}
                  </option>
                </select>
              </div>

              <div v-else-if="element.type === 'slider'" class="preview-slider">
                <span class="slider-label" :style="getFontStyles(element)">
                  {{ element.properties.label || 'Слайдер' }}
                </span>
                <div class="slider-dots">
                  <span
                    v-for="dot in element.properties.max || 10"
                    :key="dot"
                    :class="{
                      filled: dot <= (element.properties.currentValue || element.properties.defaultValue || 0),
                      empty: dot > (element.properties.currentValue || element.properties.defaultValue || 0)
                    }"
                  >
                    <template v-if="dot <= (element.properties.currentValue || element.properties.defaultValue || 0)">●</template>
                    <template v-else>○</template>
                  </span>
                </div>
                <div class="slider-value" :style="getFontStyles(element)">
                  {{ element.properties.currentValue || element.properties.defaultValue || 0 }}/{{ element.properties.max || 10 }}
                </div>
              </div>
            </div>
            <div class="resize-handle" @mousedown.stop="startResize(element, $event)"></div>
          </div>
        </div>
      </section>

      <aside class="properties-panel" v-if="selectedElement">
        <h3>Свойства элемента</h3>
        <div class="properties-form">
          <label>
            Название
            <input v-model="selectedElement.name" type="text" />
          </label>

          <template v-if="selectedElement.type === 'header'">
            <label>
              Текст
              <input v-model="selectedElement.properties.text" type="text" />
            </label>
            <label>
              Размер шрифта
              <input 
                v-model.number="selectedElement.properties.fontSize" 
                type="number" 
                min="8" 
                max="30"
                @input="clampFontSize"
              />
            </label>
            <label>
              Шрифт
              <select v-model="selectedElement.properties.fontFamily">
                <option value="">По умолчанию</option>
                <option value="'Kelly Slab', cursive">Kelly Slab</option>
                <option value="Arial, sans-serif">Arial</option>
                <option value="'Times New Roman', serif">Times New Roman</option>
                <option value="'Courier New', monospace">Courier New</option>
                <option value="Georgia, serif">Georgia</option>
              </select>
            </label>
            <label class="checkbox">
              <input v-model="selectedElement.properties.bold" type="checkbox" />
              Жирный текст
            </label>
            <label>
              Выравнивание
              <select v-model="selectedElement.properties.align">
                <option value="left">По левому краю</option>
                <option value="center">По центру</option>
                <option value="right">По правому краю</option>
              </select>
            </label>
          </template>

          <template v-else-if="selectedElement.type === 'text'">
            <label>
              Метка
              <input v-model="selectedElement.properties.label" type="text" />
            </label>
            <label>
              Подсказка
              <input v-model="selectedElement.properties.placeholder" type="text" />
            </label>
            <label>
              Размер шрифта
              <input 
                v-model.number="selectedElement.properties.fontSize" 
                type="number" 
                min="8" 
                max="30"
                @input="clampFontSize"
              />
            </label>
            <label>
              Шрифт
              <select v-model="selectedElement.properties.fontFamily">
                <option value="">По умолчанию</option>
                <option value="'Kelly Slab', cursive">Kelly Slab</option>
                <option value="Arial, sans-serif">Arial</option>
                <option value="'Times New Roman', serif">Times New Roman</option>
                <option value="'Courier New', monospace">Courier New</option>
                <option value="Georgia, serif">Georgia</option>
              </select>
            </label>
            <label class="checkbox">
              <input v-model="selectedElement.properties.bold" type="checkbox" />
              Жирный текст
            </label>
            <label>
              Максимальная длина
              <input v-model.number="selectedElement.properties.maxLength" type="number" min="1" max="500" />
            </label>
            <label class="checkbox">
              <input v-model="selectedElement.properties.multiline" type="checkbox" />
              Многострочный
            </label>
          </template>

          <template v-else-if="selectedElement.type === 'image'">
            <label>
              Метка
              <input v-model="selectedElement.properties.label" type="text" />
            </label>
            <label>
              Размер шрифта
              <input 
                v-model.number="selectedElement.properties.fontSize" 
                type="number" 
                min="8" 
                max="30"
                @input="clampFontSize"
              />
            </label>
            <label>
              Шрифт
              <select v-model="selectedElement.properties.fontFamily">
                <option value="">По умолчанию</option>
                <option value="'Kelly Slab', cursive">Kelly Slab</option>
                <option value="Arial, sans-serif">Arial</option>
                <option value="'Times New Roman', serif">Times New Roman</option>
                <option value="'Courier New', monospace">Courier New</option>
                <option value="Georgia, serif">Georgia</option>
              </select>
            </label>
            <label class="checkbox">
              <input v-model="selectedElement.properties.bold" type="checkbox" />
              Жирный текст
            </label>
            <label>
              Максимальный размер (KB)
              <input
                v-model.number="selectedElement.properties.maxSize"
                type="number"
                :min="MIN_IMAGE_SIZE_KB"
                :max="IMAGE_SIZE_LIMIT_KB"
                @change="clampImageMaxSize"
              />
            </label>
          </template>

          <template v-else-if="selectedElement.type === 'table'">
            <label>
              Строки
              <input v-model.number="selectedElement.properties.rows" type="number" min="1" max="10" @change="resetTableDimensions" />
            </label>
            <label>
              Колонки
              <input v-model.number="selectedElement.properties.columns" type="number" min="1" max="10" @change="resetTableDimensions" />
            </label>

            <label>
              Размер шрифта
              <input 
                v-model.number="selectedElement.properties.fontSize" 
                type="number" 
                min="8" 
                max="30"
                @input="clampFontSize"
              />
            </label>
            <label>
              Шрифт
              <select v-model="selectedElement.properties.fontFamily">
                <option value="">По умолчанию</option>
                <option value="'Kelly Slab', cursive">Kelly Slab</option>
                <option value="Arial, sans-serif">Arial</option>
                <option value="'Times New Roman', serif">Times New Roman</option>
                <option value="'Courier New', monospace">Courier New</option>
                <option value="Georgia, serif">Georgia</option>
              </select>
            </label>
            <label class="checkbox">
              <input v-model="selectedElement.properties.bold" type="checkbox" />
              Жирный текст
            </label>
          </template>

          <template v-else-if="selectedElement.type === 'checkbox'">
            <label>
              Метка
              <input v-model="selectedElement.properties.label" type="text" />
            </label>
            <label>
              Размер шрифта
              <input 
                v-model.number="selectedElement.properties.fontSize" 
                type="number" 
                min="8" 
                max="30"
                @input="clampFontSize"
              />
            </label>
            <label>
              Шрифт
              <select v-model="selectedElement.properties.fontFamily">
                <option value="">По умолчанию</option>
                <option value="'Kelly Slab', cursive">Kelly Slab</option>
                <option value="Arial, sans-serif">Arial</option>
                <option value="'Times New Roman', serif">Times New Roman</option>
                <option value="'Courier New', monospace">Courier New</option>
                <option value="Georgia, serif">Georgia</option>
              </select>
            </label>
            <label class="checkbox">
              <input v-model="selectedElement.properties.bold" type="checkbox" />
              Жирный текст
            </label>
            <label class="checkbox">
              <input v-model="selectedElement.properties.checked" type="checkbox" />
              Выбрано по умолчанию
            </label>
          </template>

          <template v-else-if="selectedElement.type === 'radio'">
            <label>
              Метка
              <input v-model="selectedElement.properties.label" type="text" />
            </label>
            <label>
              Размер шрифта
              <input 
                v-model.number="selectedElement.properties.fontSize" 
                type="number" 
                min="8" 
                max="30"
                @input="clampFontSize"
              />
            </label>
            <label>
              Шрифт
              <select v-model="selectedElement.properties.fontFamily">
                <option value="">По умолчанию</option>
                <option value="'Kelly Slab', cursive">Kelly Slab</option>
                <option value="Arial, sans-serif">Arial</option>
                <option value="'Times New Roman', serif">Times New Roman</option>
                <option value="'Courier New', monospace">Courier New</option>
                <option value="Georgia, serif">Georgia</option>
              </select>
            </label>
            <label class="checkbox">
              <input v-model="selectedElement.properties.bold" type="checkbox" />
              Жирный текст
            </label>
            <div class="options">
              <div v-for="(option, index) in selectedElement.properties.options" :key="index" class="option-row">
                <input v-model="selectedElement.properties.options[index]" type="text" />
                <button class="btn-option" @click.prevent="removeRadioOption(index)">×</button>
              </div>
              <button class="btn btn-light" @click.prevent="addRadioOption">Добавить вариант</button>
            </div>
          </template>

          <template v-else-if="selectedElement.type === 'select'">
            <label>
              Метка
              <input v-model="selectedElement.properties.label" type="text" />
            </label>
            <label>
              Размер шрифта
              <input 
                v-model.number="selectedElement.properties.fontSize" 
                type="number" 
                min="8" 
                max="30"
                @input="clampFontSize"
              />
            </label>
            <label>
              Шрифт
              <select v-model="selectedElement.properties.fontFamily">
                <option value="">По умолчанию</option>
                <option value="'Kelly Slab', cursive">Kelly Slab</option>
                <option value="Arial, sans-serif">Arial</option>
                <option value="'Times New Roman', serif">Times New Roman</option>
                <option value="'Courier New', monospace">Courier New</option>
                <option value="Georgia, serif">Georgia</option>
              </select>
            </label>
            <label class="checkbox">
              <input v-model="selectedElement.properties.bold" type="checkbox" />
              Жирный текст
            </label>
            <div class="options">
              <div v-for="(option, index) in selectedElement.properties.options" :key="index" class="option-row">
                <input v-model="selectedElement.properties.options[index]" type="text" />
                <button class="btn-option" @click.prevent="removeSelectOption(index)">×</button>
              </div>
              <button class="btn btn-light" @click.prevent="addSelectOption">Добавить вариант</button>
            </div>
          </template>

          <template v-else-if="selectedElement.type === 'slider'">
            <label>
              Метка
              <input v-model="selectedElement.properties.label" type="text" />
            </label>
            <label>
              Размер шрифта
              <input 
                v-model.number="selectedElement.properties.fontSize" 
                type="number" 
                min="8" 
                max="30"
                @input="clampFontSize"
              />
            </label>
            <label>
              Шрифт
              <select v-model="selectedElement.properties.fontFamily">
                <option value="">По умолчанию</option>
                <option value="'Kelly Slab', cursive">Kelly Slab</option>
                <option value="Arial, sans-serif">Arial</option>
                <option value="'Times New Roman', serif">Times New Roman</option>
                <option value="'Courier New', monospace">Courier New</option>
                <option value="Georgia, serif">Georgia</option>
              </select>
            </label>
            <label class="checkbox">
              <input v-model="selectedElement.properties.bold" type="checkbox" />
              Жирный текст
            </label>
            <label>
              Количество точек
              <input v-model.number="selectedElement.properties.max" type="number" min="1" max="20" @change="clampSliderMax" />
            </label>
          </template>

          <label>
            Позиция X
            <input v-model.number="selectedElement.x" type="number" min="0" :max="a4Width" @change="enforceSelectionBounds" />
          </label>
          <label>
            Позиция Y
            <input v-model.number="selectedElement.y" type="number" min="0" :max="a4Height" @change="enforceSelectionBounds" />
          </label>
          <label>
            Ширина
            <input v-model.number="selectedElement.width" type="number" :min="minWidth" :max="a4Width" @change="enforceSelectionBounds" />
          </label>
          <label>
            Высота
            <input v-model.number="selectedElement.height" type="number" :min="minHeight" :max="a4Height" @change="enforceSelectionBounds" />
          </label>
        </div>
      </aside>
    </main>

    <div v-if="showPreview" class="preview-overlay" @click="closePreview">
      <div class="preview-modal" @click.stop>
        <div class="preview-actions">
          <button class="btn" @click="closePreview">Закрыть</button>
          <button class="btn btn-primary" @click="printTemplate">Печать</button>
        </div>
        <div id="preview-canvas" class="a4-canvas preview">
          <div class="print-margins">
            <div class="print-margin top"></div>
            <div class="print-margin right"></div>
            <div class="print-margin bottom"></div>
            <div class="print-margin left"></div>
          </div>
          
          <div class="canvas-grid"></div>
          <div
            v-for="element in placedElements"
            :key="'preview-' + element.id"
            class="canvas-element"
            :class="{
              'no-labels': hideLabelsAndBorders
            }"
            :style="{
              left: element.x + 'px',
              top: element.y + 'px',
              width: element.width + 'px',
              height: element.height + 'px'
            }"
          >
            <div class="element-body">
              <div v-if="element.type === 'header'" class="preview-header" :style="getHeaderStyles(element)">
                {{ element.properties.text || 'Заголовок' }}
              </div>

              <div v-else-if="element.type === 'text'" class="preview-text">
                <div 
                  class="text-preview-wrapper"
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
                    :placeholder="element.properties.placeholder || 'Введите текст…'"
                    :style="{ 
                      fontSize: (element.properties.fontSize || 14) + 'px',
                      fontFamily: element.properties.fontFamily || 'inherit',
                      fontWeight: element.properties.bold ? 'bold' : 'normal'
                    }"
                    disabled
                    class="text-preview-textarea"
                  ></textarea>
                  <input
                    v-else
                    type="text"
                    :placeholder="element.properties.placeholder || 'Введите текст…'"
                    :style="{ 
                      fontSize: (element.properties.fontSize || 14) + 'px',
                      fontFamily: element.properties.fontFamily || 'inherit',
                      fontWeight: element.properties.bold ? 'bold' : 'normal'
                    }"
                    disabled
                    class="text-preview-input"
                  />
                </div>
              </div>

              <div v-else-if="element.type === 'image'" class="preview-image">
                <div class="image-placeholder">
                  📷 {{ element.properties.label || 'Изображение' }}
                </div>
              </div>

              <div v-else-if="element.type === 'table'" class="preview-table">
                <div
                  class="table-grid"
                  :style="{
                    gridTemplateColumns: `repeat(${element.properties.columns || 2}, 1fr)`,
                    gridTemplateRows: `repeat(${element.properties.rows || 2}, 1fr)`
                  }"
                >
                  <div
                    v-for="cell in getTableCells(element)"
                    :key="'preview-modal-cell-' + cell.id"
                    class="table-cell"
                  >
                    <input
                      type="text"
                      :placeholder="cell.placeholder"
                      disabled
                      class="table-input"
                      :style="getFontStyles(element)"
                    />
                  </div>
                </div>
              </div>


              <div v-else-if="element.type === 'checkbox'" class="preview-checkbox">
                <label>
                  <input type="checkbox" :checked="element.properties.checked" disabled />
                  {{ element.properties.label || 'Флажок' }}
                </label>
              </div>

              <div v-else-if="element.type === 'radio'" class="preview-radio">
                <span class="radio-label">{{ element.properties.label || 'Переключатель' }}</span>
                <div class="radio-options">
                  <label
                    v-for="(option, index) in element.properties.options || ['Вариант 1', 'Вариант 2']"
                    :key="'preview-radio-' + index"
                  >
                    <input type="radio" :checked="index === element.properties.defaultIndex" disabled />
                    {{ option }}
                  </label>
                </div>
              </div>

              <div v-else-if="element.type === 'select'" class="preview-select">
                <label>{{ element.properties.label || 'Выпадающий список' }}</label>
                <select disabled>
                  <option
                    v-for="(option, index) in element.properties.options || ['Вариант 1', 'Вариант 2']"
                    :key="'preview-select-' + index"
                  >
                    {{ option }}
                  </option>
                </select>
              </div>

              <div v-else-if="element.type === 'slider'" class="preview-slider">
                <span class="slider-label">{{ element.properties.label || 'Слайдер' }}</span>
                <div class="slider-dots">
                  <span
                    v-for="dot in element.properties.max || 10"
                    :key="'preview-dot-' + dot"
                    :class="{
                      filled: dot <= (element.properties.currentValue || element.properties.defaultValue || 0),
                      empty: dot > (element.properties.currentValue || element.properties.defaultValue || 0)
                    }"
                  >
                    <template v-if="dot <= (element.properties.currentValue || element.properties.defaultValue || 0)">●</template>
                    <template v-else>○</template>
                  </span>
                </div>
                <div class="slider-value">
                  {{ element.properties.currentValue || element.properties.defaultValue || 0 }}/{{ element.properties.max || 10 }}
                </div>
              </div>
            </div>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { onMounted, ref, watch } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import api from '../services/api';
import { useAuthStore } from '../stores/authStore';
import { useTemplateImportStore } from '../stores/templateImportStore';
import { decodeUserIdFromToken } from '../utils/auth';
import type {
  ElementKind,
  TemplateElementResponse,
  TemplateResponse,
  TemplateExportElement,
  TemplateExportModel
} from '../types/template';

interface ElementDefinition {
  id: number;
  key: ElementKind;
  name: string;
  icon: string;
  defaultWidth: number;
  defaultHeight: number;
  defaultProperties: Record<string, any>;
}

interface PlacedElement {
  id: number;
  dbId: number | null;
  elementTypeId: number;
  type: ElementKind;
  name: string;
  x: number;
  y: number;
  width: number;
  height: number;
  properties: Record<string, any>;
}

const route = useRoute();
const router = useRouter();
const auth = useAuthStore();
const templateImportStore = useTemplateImportStore();

const currentTemplateId = ref<number | null>(parseTemplateId(route.params.id));
const templateName = ref('Новый шаблон');
const templateDescription = ref('');
const saving = ref(false);
const saveMessage = ref('');
const saveError = ref('');
const lastJsonSnapshot = ref('');
const lastExportUrl = ref<string | null>(null);
const showPreview = ref(false);
const templateAuthorName = ref<string | null>(null);
const importedFromJson = ref(false);

const availableElements = ref<ElementDefinition[]>([]);
const elementDefinitions = ref(new Map<number, ElementDefinition>());
const placedElements = ref<PlacedElement[]>([]);
const selectedElement = ref<PlacedElement | null>(null);
const nextElementId = ref(1);

const a4Width = 794;
const a4Height = 1123;
const minWidth = 50;
const minHeight = 30;
const IMAGE_SIZE_LIMIT_KB = 5000;
const MIN_IMAGE_SIZE_KB = 1;
const hideLabelsAndBorders = ref(false);

const printMargin = 38; 
const printableArea = {
  x: printMargin,
  y: printMargin,
  width: a4Width - printMargin * 2,
  height: a4Height - printMargin * 2
};

const typeMinDimensions: Partial<Record<ElementKind, { width: number; height: number }>> = {
  header: { width: 260, height: 70 },
  text: { width: 260, height: 90 },
  image: { width: 180, height: 180 },
  table: { width: 320, height: 180 },
  checkbox: { width: 200, height: 70 },
  radio: { width: 240, height: 110 },
  select: { width: 220, height: 90 },
  slider: { width: 260, height: 100 }
};

const elementKeyById: Record<number, ElementKind> = {
  1: 'header',
  2: 'text',
  3: 'image',
  4: 'table',
  5: 'checkbox',
  6: 'radio',
  7: 'select',
  8: 'slider'
};

const elementIcons: Record<ElementKind, string> = {
  header: '📝',
  text: '📄',
  image: '🖼️',
  table: '📊',
  checkbox: '☑️',
  radio: '🔘',
  select: '📋',
  slider: '⭕'
};

const defaultProperties: Record<ElementKind, Record<string, any>> = {
  header: { 
    text: 'Новый заголовок', 
    fontSize: 20, 
    bold: true, 
    align: 'left',
    fontFamily: ''
  },
  text: { 
    label: 'Текстовое поле', 
    placeholder: 'Введите текст…', 
    maxLength: 100, 
    multiline: false,
    fontSize: 14,
    fontFamily: '',
    bold: false
  },
  image: { 
    label: 'Изображение', 
    maxSize: 2048, 
    allowedFormats: ['jpg', 'png'],
    fontSize: 14,
    fontFamily: '',
    bold: false
  },
  table: { 
    rows: 2, 
    columns: 2, 
    borderWidth: 1,
    fontSize: 14,
    fontFamily: '',
    bold: false
  },
  checkbox: { 
    label: 'Новый флажок', 
    checked: false,
    fontSize: 14,
    fontFamily: '',
    bold: false
  },
  radio: { 
    label: 'Переключатель', 
    options: ['Вариант 1', 'Вариант 2'], 
    defaultIndex: 0,
    fontSize: 14,
    fontFamily: '',
    bold: false
  },
  select: { 
    label: 'Выпадающий список', 
    options: ['Вариант 1', 'Вариант 2', 'Вариант 3'],
    fontSize: 14,
    fontFamily: '',
    bold: false
  },
  slider: { 
    label: 'Слайдер', 
    min: 0, 
    max: 10, 
    defaultValue: 5,
    fontSize: 14,
    fontFamily: '',
    bold: false
  }
};

const getHeaderStyles = (element: PlacedElement) => {
  return {
    fontSize: (element.properties.fontSize || 20) + 'px',
    fontFamily: element.properties.fontFamily || 'inherit',
    fontWeight: element.properties.bold ? 'bold' : 'normal',
    textAlign: element.properties.align || 'left'
  };
};

function parseTemplateId(id: unknown): number | null {
  if (typeof id === 'string') {
    if (id === 'new' || !id.trim()) {
      return null;
    }
    const parsed = Number(id);
    return Number.isFinite(parsed) ? parsed : null;
  }
  if (typeof id === 'number' && Number.isFinite(id)) {
    return id;
  }
  return null;
}

function deepClone<T>(value: T): T {
  return JSON.parse(JSON.stringify(value)) as T;
}

function parseProperties(raw: unknown): Record<string, any> {
  if (!raw) {
    return {};
  }
  if (typeof raw === 'string') {
    try {
      return JSON.parse(raw);
    } catch (error) {
      console.warn('Не удалось разобрать свойства элемента', error);
      return {};
    }
  }
  if (typeof raw === 'object') {
    return deepClone(raw as Record<string, any>);
  }
  return {};
}

function normalizeProperties(kind: ElementKind, incoming: Record<string, any>, definition?: ElementDefinition): Record<string, any> {
  const defaults = definition?.defaultProperties ?? defaultProperties[kind];
  const merged = { ...deepClone(defaults), ...deepClone(incoming) };

  if (merged.fontSize) {
    merged.fontSize = clamp(Number(merged.fontSize), 8, 30);
  }

  if (kind === 'image') {
    const raw = Number(merged.maxSize);
    if (Number.isFinite(raw)) {
      merged.maxSize = clamp(Math.round(raw), MIN_IMAGE_SIZE_KB, IMAGE_SIZE_LIMIT_KB);
    } else {
      const fallback = Number(defaults?.maxSize) || defaultProperties.image.maxSize;
      merged.maxSize = clamp(Math.round(fallback), MIN_IMAGE_SIZE_KB, IMAGE_SIZE_LIMIT_KB);
    }
  }

  return merged;
}

function ensureOptions(element: PlacedElement) {
  if (element.type === 'radio') {
    if (!Array.isArray(element.properties.options) || !element.properties.options.length) {
      element.properties.options = ['Вариант 1', 'Вариант 2'];
    }
    if (typeof element.properties.defaultIndex !== 'number') {
      element.properties.defaultIndex = 0;
    }
  }
  if (element.type === 'select') {
    if (!Array.isArray(element.properties.options) || !element.properties.options.length) {
      element.properties.options = ['Вариант 1', 'Вариант 2'];
    }
  }
  if (element.type === 'slider') {
    element.properties.max = clamp(Number(element.properties.max) || 10, 1, 20);
  }

  if (element.properties.fontSize) {
    element.properties.fontSize = clamp(Number(element.properties.fontSize), 8, 30);
  }
}

function clamp(value: number, min: number, max: number) {
  return Math.min(Math.max(value, min), max);
}

function getMinimumDimensions(element: PlacedElement) {
  if (element.type === 'table') {
    const rows = element.properties.rows || 2;
    const columns = element.properties.columns || 2;
    const PADDING = 16;
    
    return {
      width: Math.max(80 * columns + PADDING, typeMinDimensions.table?.width || minWidth),
      height: Math.max(28 * rows + PADDING, typeMinDimensions.table?.height || minHeight)
    };
  }
  
  const override = typeMinDimensions[element.type];
  return {
    width: override?.width ?? minWidth,
    height: override?.height ?? minHeight
  };
}

function enforceBounds(element: PlacedElement) {
  const minimums = getMinimumDimensions(element);
  
  element.width = clamp(Math.round(element.width), minimums.width, printableArea.width);
  element.height = clamp(Math.round(element.height), minimums.height, printableArea.height);
  
  const maxX = printableArea.x + printableArea.width - element.width;
  const maxY = printableArea.y + printableArea.height - element.height;
  
  element.x = clamp(Math.round(element.x), printableArea.x, maxX);
  element.y = clamp(Math.round(element.y), printableArea.y, maxY);
}

function enforceSelectionBounds() {
  if (!selectedElement.value) {
    return;
  }
  enforceBounds(selectedElement.value);
}

function clampImageMaxSize() {
  if (!selectedElement.value || selectedElement.value.type !== 'image') {
    return;
  }

  const current = Number(selectedElement.value.properties.maxSize);
  if (!Number.isFinite(current)) {
    selectedElement.value.properties.maxSize = defaultProperties.image.maxSize;
    return;
  }

  selectedElement.value.properties.maxSize = clamp(
    Math.round(current),
    MIN_IMAGE_SIZE_KB,
    IMAGE_SIZE_LIMIT_KB
  );
}

function makePlacedElement(definition: ElementDefinition, x: number, y: number): PlacedElement {
  const element: PlacedElement = {
    id: nextElementId.value++,
    dbId: null,
    elementTypeId: definition.id,
    type: definition.key,
    name: definition.name,
    x,
    y,
    width: definition.defaultWidth,
    height: definition.defaultHeight,
    properties: deepClone(definition.defaultProperties)
  };
  
  if (definition.key === 'table') {
    updateTableElementSize(element, element.properties.rows || 2, element.properties.columns || 2);
  }
  
  const minimums = getMinimumDimensions(element);
  element.width = Math.max(element.width, minimums.width);
  element.height = Math.max(element.height, minimums.height);
  
  enforceBounds(element);
  ensureOptions(element);
  return element;
}

function mapFromResponse(response: TemplateElementResponse): PlacedElement {
  const definition = elementDefinitions.value.get(response.elementTypeId);
  const kind = definition?.key ?? elementKeyById[response.elementTypeId] ?? 'text';
  const element: PlacedElement = {
    id: nextElementId.value++,
    dbId: response.id,
    elementTypeId: response.elementTypeId,
    type: kind,
    name: response.elementTypeName || definition?.name || 'Элемент',
    x: response.x ?? 0,
    y: response.y ?? 0,
    width: response.width ?? definition?.defaultWidth ?? 100,
    height: response.height ?? definition?.defaultHeight ?? 40,
    properties: normalizeProperties(kind, parseProperties(response.properties), definition)
  };
  const minimums = getMinimumDimensions(element);
  element.width = Math.max(element.width, minimums.width);
  element.height = Math.max(element.height, minimums.height);
  enforceBounds(element);
  ensureOptions(element);
  return element;
}

function mapFromExport(exportElement: TemplateExportElement): PlacedElement {
  const definition = elementDefinitions.value.get(exportElement.elementTypeId);
  const kind = definition?.key ?? elementKeyById[exportElement.elementTypeId] ?? 'text';
  const element: PlacedElement = {
    id: nextElementId.value++,
    dbId: null,
    elementTypeId: exportElement.elementTypeId,
    type: kind,
    name: exportElement.elementTypeName || definition?.name || 'Элемент',
    x: exportElement.x ?? 0,
    y: exportElement.y ?? 0,
    width: exportElement.width ?? definition?.defaultWidth ?? 100,
    height: exportElement.height ?? definition?.defaultHeight ?? 40,
    properties: normalizeProperties(kind, parseProperties(exportElement.properties), definition)
  };
  const minimums = getMinimumDimensions(element);
  element.width = Math.max(element.width, minimums.width);
  element.height = Math.max(element.height, minimums.height);
  enforceBounds(element);
  ensureOptions(element);
  return element;
}

function clearImportQuery() {
  if (!route.query.import) {
    return;
  }
  const sanitized: Record<string, any> = {};
  const currentQuery = route.query as Record<string, any>;
  for (const key in currentQuery) {
    if (Object.prototype.hasOwnProperty.call(currentQuery, key) && key !== 'import') {
      sanitized[key] = currentQuery[key];
    }
  }
  router.replace({ name: 'TemplateEditor', params: { id: 'new' }, query: sanitized });
}

function applyImportedTemplate(imported: TemplateExportModel) {
  templateName.value = imported.title || 'Новый шаблон';
  templateDescription.value = imported.description || '';
  templateAuthorName.value = imported.authorName ?? null;
  importedFromJson.value = true;
  lastJsonSnapshot.value = '';
  lastExportUrl.value = null;
  nextElementId.value = 1;
  placedElements.value = (imported.elements || []).map(mapFromExport);
  selectedElement.value = null;
  templateImportStore.clear();
  clearImportQuery();
}

async function loadElementTypes() {
  try {
    const { data } = await api.get('/elementtypes');
    const mapped: ElementDefinition[] = data
      .map((item: any) => {
        const key = elementKeyById[item.id as number];
        if (!key) {
          return null;
        }
        const defaults = normalizeProperties(key, parseProperties(item.defaultProperties));
        
        const defaultHeight = key === 'slider' 
          ? Math.max(item.defaultHeight || 40, 140)
          : item.defaultHeight || 40;
          
        return {
          id: item.id,
          key,
          name: item.name || `Элемент ${item.id}`,
          icon: elementIcons[key],
          defaultWidth: item.defaultWidth || 120,
          defaultHeight: defaultHeight,
          defaultProperties: defaults
        } as ElementDefinition;
      })
      .filter(Boolean);

    availableElements.value = mapped as ElementDefinition[];
    elementDefinitions.value = new Map((mapped as ElementDefinition[]).map(def => [def.id, def]));
  } catch (error) {
    console.error('Ошибка загрузки типов элементов', error);
    saveError.value = 'Не удалось загрузить типы элементов';
  }
}

async function loadTemplate() {
  const templateId = currentTemplateId.value;
  if (templateId === null) {
    const queryName = typeof route.query.name === 'string' ? route.query.name.trim() : '';
    const queryDescription = typeof route.query.description === 'string' ? route.query.description.trim() : '';
    const importedTemplate = route.query.import === 'json' ? templateImportStore.template : null;

    if (importedTemplate) {
      applyImportedTemplate(importedTemplate);
      return;
    }

    if (route.query.import === 'json') {
      clearImportQuery();
    }

    importedFromJson.value = false;
    templateAuthorName.value = null;
    templateName.value = queryName || 'Новый шаблон';
    templateDescription.value = queryDescription || '';
    placedElements.value = [];
    selectedElement.value = null;
    lastJsonSnapshot.value = '';
    lastExportUrl.value = null;
    templateImportStore.clear();
    return;
  }

  try {
    const wasImported = importedFromJson.value;
    const response = await api.get(`/templates/${templateId}`);
    const data = response.data as TemplateResponse;
    templateName.value = data.title || 'Шаблон';
    templateDescription.value = data.description || '';
    lastJsonSnapshot.value = data.jsonSnapshot || '';
    lastExportUrl.value = data.exportUrl ?? null;
    nextElementId.value = 1;
    placedElements.value = (data.elements || []).map(mapFromResponse);
    selectedElement.value = null;
    if (!wasImported || !templateAuthorName.value) {
      templateAuthorName.value = data.authorName ?? null;
    }
    if (!wasImported) {
      importedFromJson.value = false;
    }
  } catch (error) {
    console.error('Ошибка загрузки шаблона', error);
    saveError.value = 'Не удалось загрузить шаблон';
  }
}

function onPaletteDragStart(event: DragEvent, elementTypeId: number) {
  event.dataTransfer?.setData('elementTypeId', String(elementTypeId));
}

function onCanvasDrop(event: DragEvent) {
  const rawId = event.dataTransfer?.getData('elementTypeId');
  if (!rawId) {
    return;
  }
  const elementTypeId = Number(rawId);
  const definition = elementDefinitions.value.get(elementTypeId);
  if (!definition) {
    return;
  }

  const rect = (event.currentTarget as HTMLElement).getBoundingClientRect();
  const dropX = event.clientX - rect.left;
  const dropY = event.clientY - rect.top;

  if (dropX < printableArea.x || dropX > printableArea.x + printableArea.width ||
      dropY < printableArea.y || dropY > printableArea.y + printableArea.height) {
    return;
  }

  const minimums = typeMinDimensions[definition.key] ?? { width: minWidth, height: minHeight };
  const baseWidth = Math.max(definition.defaultWidth, minimums.width);
  const baseHeight = Math.max(definition.defaultHeight, minimums.height);

  const element = makePlacedElement(
    definition,
    Math.round(dropX - baseWidth / 2),
    Math.round(dropY - baseHeight / 2)
  );

  placedElements.value.push(element);
  selectElement(element);
}

function selectElement(element: PlacedElement | null) {
  selectedElement.value = element;
}

function deselectElement() {
  selectedElement.value = null;
}

function removeElement(elementId: number) {
  placedElements.value = placedElements.value.filter(item => item.id !== elementId);
  if (selectedElement.value?.id === elementId) {
    selectedElement.value = null;
  }
}

function startDrag(element: PlacedElement, event: MouseEvent) {
  selectElement(element);
  const startX = event.clientX;
  const startY = event.clientY;
  const initialX = element.x;
  const initialY = element.y;

  const onMove = (moveEvent: MouseEvent) => {
    const deltaX = moveEvent.clientX - startX;
    const deltaY = moveEvent.clientY - startY;
    element.x = initialX + deltaX;
    element.y = initialY + deltaY;
    enforceBounds(element);
  };

  const onUp = () => {
    document.removeEventListener('mousemove', onMove);
    document.removeEventListener('mouseup', onUp);
  };

  document.addEventListener('mousemove', onMove);
  document.addEventListener('mouseup', onUp);
}

function startResize(element: PlacedElement, event: MouseEvent) {
  const startX = event.clientX;
  const startY = event.clientY;
  const initialWidth = element.width;
  const initialHeight = element.height;

  const onMove = (moveEvent: MouseEvent) => {
    const deltaX = moveEvent.clientX - startX;
    const deltaY = moveEvent.clientY - startY;
    element.width = initialWidth + deltaX;
    element.height = initialHeight + deltaY;
    enforceBounds(element);
  };

  const onUp = () => {
    document.removeEventListener('mousemove', onMove);
    document.removeEventListener('mouseup', onUp);
  };

  document.addEventListener('mousemove', onMove);
  document.addEventListener('mouseup', onUp);
}

function addRadioOption() {
  if (!selectedElement.value || selectedElement.value.type !== 'radio') {
    return;
  }
  const options = selectedElement.value.properties.options as string[];
  options.push(`Вариант ${options.length + 1}`);
}

function removeRadioOption(index: number) {
  if (!selectedElement.value || selectedElement.value.type !== 'radio') {
    return;
  }
  const options = selectedElement.value.properties.options as string[];
  if (options.length > 1) {
    options.splice(index, 1);
  }
}

function addSelectOption() {
  if (!selectedElement.value || selectedElement.value.type !== 'select') {
    return;
  }
  const options = selectedElement.value.properties.options as string[];
  options.push(`Вариант ${options.length + 1}`);
}

function removeSelectOption(index: number) {
  if (!selectedElement.value || selectedElement.value.type !== 'select') {
    return;
  }
  const options = selectedElement.value.properties.options as string[];
  if (options.length > 1) {
    options.splice(index, 1);
  }
}

function resetTableDimensions() {
  if (!selectedElement.value || selectedElement.value.type !== 'table') {
    return;
  }
  
  selectedElement.value.properties.rows = clamp(Number(selectedElement.value.properties.rows) || 1, 1, 10);
  selectedElement.value.properties.columns = clamp(Number(selectedElement.value.properties.columns) || 1, 1, 10);
  
  const newRows = selectedElement.value.properties.rows;
  const newColumns = selectedElement.value.properties.columns;
  
  updateTableElementSize(selectedElement.value, newRows, newColumns);
  enforceSelectionBounds();
}

function updateTableElementSize(element: PlacedElement, rows: number, columns: number) {
  const MIN_CELL_WIDTH = 80;
  const MIN_CELL_HEIGHT = 28;
  const PADDING = 16; 
  const BORDER_WIDTH = 2; 
  const CELL_GAP = 1;
  
  const totalCellWidth = MIN_CELL_WIDTH * columns;
  const totalGapsWidth = CELL_GAP * (columns - 1);
  const totalBordersWidth = BORDER_WIDTH * columns * 2;
  const requiredWidth = totalCellWidth + totalGapsWidth + totalBordersWidth + PADDING;
  
  const totalCellHeight = MIN_CELL_HEIGHT * rows;
  const totalGapsHeight = CELL_GAP * (rows - 1);
  const totalBordersHeight = BORDER_WIDTH * rows * 2;
  const requiredHeight = totalCellHeight + totalGapsHeight + totalBordersHeight + PADDING;
  
  element.width = Math.max(element.width, requiredWidth);
  element.height = Math.max(element.height, requiredHeight);
  
  enforceBounds(element);
  
  typeMinDimensions.table = { 
    width: requiredWidth,
    height: requiredHeight
  };
}

function clampSliderMax() {
  if (!selectedElement.value || selectedElement.value.type !== 'slider') {
    return;
  }
  selectedElement.value.properties.max = clamp(Number(selectedElement.value.properties.max) || 10, 1, 20);
}

function resolveAuthorId(): number | null {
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

function buildPayload(authorId: number) {
  return {
    title: templateName.value.trim(),
    description: templateDescription.value?.trim() || '',
    authorId,
    elements: placedElements.value.map(element => ({
      id: element.dbId,
      elementTypeId: element.elementTypeId,
      x: Math.round(element.x),
      y: Math.round(element.y),
      width: Math.round(element.width),
      height: Math.round(element.height),
      properties: element.properties
    }))
  };
}

async function saveTemplate() {
  saveError.value = '';
  saveMessage.value = '';

  if (!templateName.value.trim()) {
    saveError.value = 'Введите название шаблона';
    return;
  }
  const authorId = resolveAuthorId();
  if (!authorId) {
    saveError.value = 'Необходимо войти в систему';
    return;
  }

  const payload = buildPayload(authorId);
  const isNew = currentTemplateId.value === null;

  await persistTemplate(payload, isNew);
}

async function persistTemplate(payload: ReturnType<typeof buildPayload>, isNew: boolean) {
  try {
    saving.value = true;

    const response = isNew
      ? await api.post('/templates', payload)
      : await api.put(`/templates/${currentTemplateId.value}`, payload);

    if (response.data) {
      const data = response.data as TemplateResponse;
      currentTemplateId.value = data.id;
      templateName.value = data.title || templateName.value;
      templateDescription.value = data.description || templateDescription.value;
      lastJsonSnapshot.value = data.jsonSnapshot || '';
      lastExportUrl.value = data.exportUrl ?? null;
      nextElementId.value = 1;
      placedElements.value = (data.elements || []).map(mapFromResponse);

      if (!importedFromJson.value || !templateAuthorName.value) {
        templateAuthorName.value = data.authorName ?? templateAuthorName.value;
      }

      if (isNew) {
        router.replace({ name: 'TemplateEditor', params: { id: data.id }, query: {} });
      }

      saveMessage.value = 'Шаблон сохранён';
      setTimeout(() => (saveMessage.value = ''), 3000);
    }
  } catch (error: any) {
    console.error('Ошибка сохранения шаблона', error);
    saveError.value = error.response?.data || 'Не удалось сохранить шаблон';
  } finally {
    saving.value = false;
  }
}

function goBack() {
  router.push('/template-creator');
}

function previewTemplate() {
  showPreview.value = true;
}

function closePreview() {
  showPreview.value = false;
}

function downloadJson() {
  if (!lastJsonSnapshot.value) {
    return;
  }
  const blob = new Blob([lastJsonSnapshot.value], { type: 'application/json' });
  const url = URL.createObjectURL(blob);
  const link = document.createElement('a');
  link.href = url;
  link.download = `${templateName.value || 'template'}.json`;
  link.click();
  URL.revokeObjectURL(url);
}

function buildPrintStyles() {
  const hideStyles = hideLabelsAndBorders.value ? `
    .canvas-element { border: none !important; }
    .element-header { display: none !important; }
  ` : '';
  
  const textFieldStyles = `
    .preview-text {
      display: flex !important;
      align-items: flex-start !important;
      width: 100% !important;
      height: 100% !important;
      box-sizing: border-box !important;
    }
    
    .preview-text .text-preview-wrapper {
      display: flex !important;
      flex-direction: row !important;
      align-items: flex-start !important;
      width: 100% !important;
      height: 100% !important;
      gap: 10px !important;
      box-sizing: border-box !important;
    }
    
    .preview-text .text-preview-wrapper.multiline-mode {
      display: flex !important;
      flex-direction: column !important;
      align-items: flex-start !important;
      width: 100% !important;
      height: 100% !important;
      gap: 6px !important;
      box-sizing: border-box !important;
    }
    
    .preview-text .text-preview-wrapper:not(.multiline-mode) {
      display: flex !important;
      flex-direction: row !important;
      align-items: center !important;
      width: 100% !important;
      height: 100% !important;
      gap: 10px !important;
      box-sizing: border-box !important;
    }
    
    .preview-text label.text-label {
      font-size: 0.85rem !important;
      color: #2C1810 !important;
      white-space: nowrap !important;
      flex-shrink: 0 !important;
      margin-top: 0 !important;
      padding-top: 2px !important;
    }
    
    .preview-text .text-preview-wrapper.multiline-mode label.text-label {
      display: block !important;
      width: 100% !important;
      margin-bottom: 4px !important;
    }
    
    .preview-text input.text-preview-input {
      flex: 1 !important;
      min-width: 0 !important;
      padding: 6px 8px !important;
      border: 1px solid #ddd !important;
      border-radius: 4px !important;
      font-size: 0.85rem !important;
      box-sizing: border-box !important;
      height: auto !important;
    }
    
    .preview-text textarea.text-preview-textarea {
      width: 100% !important;
      flex: 1 !important;
      min-height: 60px !important;
      max-height: 100% !important;
      padding: 6px 8px !important;
      border: 1px solid #ddd !important;
      border-radius: 4px !important;
      font-size: 0.85rem !important;
      resize: none !important;
      box-sizing: border-box !important;
      overflow: hidden !important;
    }
    
    .preview-text input.text-preview-input::placeholder,
    .preview-text textarea.text-preview-textarea::placeholder {
      color: transparent !important;
    }
  `;
  
  const selectStyles = `
    .preview-select {
      display: flex !important;
      flex-direction: row !important;
      align-items: center !important;
      gap: 10px !important;
      width: 100% !important;
    }
    
    .preview-select label {
      font-size: 0.85rem !important;
      color: #2C1810 !important;
      white-space: nowrap !important;
      flex-shrink: 0 !important;
    }
    
    .preview-select select {
      flex: 1 !important;
      min-width: 0 !important;
      padding: 6px 8px !important;
      border: 1px solid #ddd !important;
      border-radius: 4px !important;
      font-size: 0.85rem !important;
      appearance: none !important;
      background: white !important;
    }
    
    .preview-select select {
      color: transparent !important;
    }
    
    .preview-select select option {
      color: transparent !important;
    }
  `;
  
  const imageStyles = `
    .preview-image .image-placeholder {
      border: 1px solid #ddd !important;
      background: transparent !important;
      height: 90%;
      width: 100%;
      position: relative !important;
    }
    
    .preview-image .image-placeholder {
      font-size: 0 !important;
      line-height: 0 !important;
    }
    
    .preview-image .image-placeholder span {
      display: none !important;
    }
  `;
  
  const tableStyles = `
    .preview-table {
      width: 100% !important;
      height: 100% !important;
    }
    
    .table-grid {
      display: grid !important;
      gap: 1px !important;
      background: #ddd !important;
      border: 1px solid #ddd !important;
      height: 100% !important;
      width: 100% !important;
      grid-auto-rows: 1fr !important;
    }
    
    .table-cell {
      background: white !important;
      display: flex !important;
      align-items: stretch !important;
      min-height: 28px !important;
      padding: 0 !important;
      border: 1px solid #ddd !important;
    }
    
    .table-input {
      width: 100% !important;
      height: 100% !important;
      border: none !important;
      padding: 6px 8px !important;
      font-size: 0.8rem !important;
      box-sizing: border-box !important;
      min-height: 28px !important;
    }
    
    .table-input {
      color: white !important;
      text-indent: -9999px !important;
    }
  `;
  
  const checkboxRadioStyles = `
    .preview-checkbox {
      display: flex !important;
      align-items: center !important;
      gap: 8px !important;
    }
    
    .preview-checkbox label {
      display: flex !important;
      align-items: center !important;
      gap: 8px !important;
      width: 100% !important;
    }
    
    .preview-radio {
      display: flex !important;
      flex-direction: row !important;
      align-items: flex-start !important;
      gap: 12px !important;
      width: 100% !important;
    }
    
    .preview-radio .radio-label {
      font-size: 0.85rem !important;
      color: #2C1810 !important;
      white-space: nowrap !important;
      flex-shrink: 0 !important;
      padding-top: 2px !important;
    }
    
    .preview-radio .radio-options {
      display: flex !important;
      flex-direction: column !important;
      gap: 4px !important;
      flex: 1 !important;
    }
    
    .preview-radio .radio-options label {
      display: flex !important;
      align-items: center !important;
      gap: 6px !important;
    }
  `;
  
  return `
    @page { size: A4 portrait; margin: 10mm; }
    body { margin: 0; font-family: 'Kelly Slab', cursive; background: #ffffff; }
    .a4-canvas { position: relative; width: ${a4Width}px; height: ${a4Height}px; background: white; }
    .canvas-grid { display: none; }
    .canvas-element { position: absolute; border: 1px solid #8B4513; border-radius: 6px; background: white; }
    .element-header { display: flex; }
    .element-body { padding: 8px; height: calc(100% - 16px) !important; box-sizing: border-box !important; }
    ${hideStyles}
    ${textFieldStyles}
    ${selectStyles}
    ${checkboxRadioStyles}
    ${imageStyles}
    ${tableStyles}
    
    .preview-header { 
      font-weight: bold; 
      font-size: 16px; 
      color: #2C1810; 
      width: 100% !important;
      text-align: center !important;
    }
    
    .slider-dots { display: flex; gap: 4px; flex-wrap: wrap;}
    .slider-dots span { font-size: 1rem; }
    .slider-dots span.filled { color: #8B4513; }
    
    .preview-image span,
    .preview-image .image-label,
    .preview-image .image-placeholder > * {
      display: none !important;
    }

    input[type="text"],
    input[type="text"]:disabled,
    textarea,
    textarea:disabled,
    select,
    select:disabled {
      color: transparent !important;
      text-shadow: none !important;
    }
    
    input::placeholder,
    textarea::placeholder {
      color: #ccc !important;
      font-style: italic !important;
    }

    .element-body > div {
      width: 100% !important;
      height: 100% !important;
      display: flex !important;
      flex-direction: column !important;
    }
    
    .preview-slider {
      display: flex !important;
      flex-direction: column !important;
      gap: 6px !important;
      width: 100% !important;
    }
    
    .slider-label {
      font-size: 0.85rem !important;
      font-weight: bold !important;
      color: #2C1810 !important;
    }
    
    .slider-dots {
      display: flex !important;
      gap: 6px !important;
      flex-wrap: wrap !important;
      justify-content: flex-start !important;
    }
    
    .slider-value {
      font-size: 0.8rem !important;
      color: #666 !important;
      text-align: left !important;
    }
  `;
}

function printTemplate() {
  const preview = document.getElementById('preview-canvas');
  if (!preview) {
    return;
  }

  const html = `
    <html>
      <head>
        <title>${templateName.value}</title>
        <style>${buildPrintStyles()}</style>
      </head>
      <body>${preview.outerHTML}</body>
    </html>
  `;

  const printWindow = window.open('', '_blank', 'width=900,height=1200');
  if (!printWindow) {
    return;
  }
  printWindow.document.write(html);
  printWindow.document.close();
  printWindow.focus();
  printWindow.print();
}

watch(
  () => route.params.id,
  newValue => {
    currentTemplateId.value = parseTemplateId(newValue);
    loadTemplate();
  }
);

watch(
  () => {
    if (selectedElement.value?.type === 'table') {
      return {
        rows: selectedElement.value.properties.rows,
        columns: selectedElement.value.properties.columns
      };
    }
    return null;
  },
  (newVal, oldVal) => {
    if (newVal && oldVal && 
        (newVal.rows !== oldVal.rows || newVal.columns !== oldVal.columns)) {
      setTimeout(() => {
        if (selectedElement.value?.type === 'table') {
          updateTableElementSize(
            selectedElement.value,
            selectedElement.value.properties.rows,
            selectedElement.value.properties.columns
          );
        }
      }, 100);
    }
  },
  { deep: true }
);

onMounted(async () => {
  await loadElementTypes();
  await loadTemplate();
  
  const savedState = localStorage.getItem('hideLabelsAndBorders');
  if (savedState !== null) {
    hideLabelsAndBorders.value = savedState === 'true';
  }
});

function clampFontSize(event: Event) {
  if (!selectedElement.value) return;
  
  const input = event.target as HTMLInputElement;
  let value = parseInt(input.value);
  
  if (isNaN(value)) {
    value = selectedElement.value.type === 'header' ? 20 : 14;
  }
  
  value = Math.min(Math.max(value, 8), 30);
  
  selectedElement.value.properties.fontSize = value;
  input.value = value.toString();
}

const getFontStyles = (element: PlacedElement) => {
  return {
    fontSize: (element.properties.fontSize || 14) + 'px',
    fontFamily: element.properties.fontFamily || 'inherit',
    fontWeight: element.properties.bold ? 'bold' : 'normal'
  };
};

function toggleLabels() {
  hideLabelsAndBorders.value = !hideLabelsAndBorders.value;
}
function getTableCells(element: PlacedElement) {
  const rows = element.properties.rows || 2;
  const columns = element.properties.columns || 2;
  const cells: Array<{id: string, placeholder: string, row: number, col: number}> = [];
  
  for (let row = 1; row <= rows; row++) {
    for (let col = 1; col <= columns; col++) {
      cells.push({
        id: `${element.id}-${row}-${col}`,
        placeholder: `Ячейка ${row}-${col}`,
        row,
        col
      });
    }
  }
  
  return cells;
}
</script>

<style scoped>
.template-editor {
  min-height: 100vh;
  display: flex;
  flex-direction: column;
  background: #f8f4e9;
  font-family: 'Kelly Slab', cursive;
}

.editor-header {
  display: flex;
  justify-content: space-between;
  align-items: flex-start;
  gap: 2rem;
  padding: 1.5rem 2rem;
  background: #fff;
  border-bottom: 2px solid #e6dfcc;
}

.btn-toggle {
  padding: 0.5rem 1rem;
  background: #d4a373;
  color: #2c1810;
  border: 2px solid #b08968;
  font-size: 0.9rem;
  transition: all 0.3s ease;
  margin-top: 0.5rem;
  width: 512px;
  text-align: center;
}

.btn-toggle:hover {
  background: #b08968;
  color: white;
  transform: translateY(-2px);
}

.btn-toggle.active {
  background: #8b4513;
  color: white;
  border-color: #6b3410;
}

.canvas-element.no-labels {
  border: none !important;
}

.canvas-element.no-labels .element-header {
  display: none !important;
}

.preview .canvas-element.no-labels {
  border: none !important;
}

.preview .canvas-element.no-labels .element-header {
  display: none !important;
}

.title-block {
  display: flex;
  flex-direction: column;
  gap: 0.75rem;
  flex: 1;
  max-width: 50%;
}

.title-block h2 {
  margin: 0;
  color: #2c1810;
  display: flex;
  flex-wrap: wrap;
  gap: 0.75rem;
  align-items: baseline;
}

.author-label {
  font-size: 1rem;
  color: #5a4638;
}

.template-name,
.template-description {
  width: 100%;
  padding: 0.75rem 1rem;
  border: 1px solid #ddd;
  border-radius: 6px;
  font-size: 1rem;
  font-family: 'Kelly Slab';
  background: #fdfaf2;
}

.template-description {
  resize: none;
  font-size: 0.95rem;
  overflow-y: auto;
  min-height: 60px;
  max-height: 120px;
}

.status {
  margin: 0;
  font-size: 0.9rem;
}

.status.success {
  color: #198754;
}

.status.error {
  color: #dc3545;
}

.actions {
  display: flex;
  flex-direction: column;
  gap: 0.75rem;
}

.btn {
  padding: 0.6rem 1.2rem;
  border-radius: 6px;
  border: none;
  cursor: pointer;
  font-family: 'Kelly Slab';
  font-size: 0.95rem;
  background: #6c757d;
  color: #fff;
  transition: opacity 0.2s ease;
}

.btn:disabled {
  opacity: 0.5;
  cursor: not-allowed;
}

.btn-primary {
  background: #8b4513;
}

.btn-secondary {
  background: #5a189a;
}

.btn-light {
  background: #d4a373;
}

.editor-body {
  flex: 1;
  display: grid;
  grid-template-columns: 240px 1fr 320px;
  gap: 1px;
  background: #e6dfcc;
  min-height: 0;
}

.elements-panel {
  background: #fff;
  padding: 1rem;
  overflow-y: auto;
}

.elements-panel h3 {
  margin-top: 0;
  color: #2c1810;
}

.elements-list {
  display: flex;
  flex-direction: column;
  gap: 0.75rem;
}

.element-card {
  display: flex;
  align-items: center;
  gap: 0.75rem;
  padding: 0.8rem;
  border: 1px solid #e6dfcc;
  border-radius: 6px;
  background: #fdfaf2;
  cursor: grab;
  transition: transform 0.2s ease, background 0.2s;
}

.element-card:hover {
  transform: translateY(-2px);
  background: #f0e7d4;
}

.element-icon {
  font-size: 1.2rem;
}

.canvas-panel {
  position: relative;
  background: #f0f0f0;
  padding: 1.5rem;
  overflow: auto;
  display: flex;
  justify-content: center;
}

.a4-canvas {
  position: relative;
  width: 794px;
  height: 1123px;
  background: #fff;
  box-shadow: 0 8px 24px rgba(0, 0, 0, 0.1);
}

.print-margins {
  position: absolute;
  inset: 38px; 
  pointer-events: none;
  z-index: 1;
}

.print-margin {
  position: absolute;
  background: rgba(255, 0, 0, 0.1);
  border: 1px dashed rgba(255, 0, 0, 0.3);
}

.print-margin.top {
  top: 0;
  left: 0;
  right: 0;
  height: 1px;
}

.print-margin.right {
  top: 0;
  right: 0;
  bottom: 0;
  width: 1px;
}

.print-margin.bottom {
  bottom: 0;
  left: 0;
  right: 0;
  height: 1px;
}

.print-margin.left {
  top: 0;
  left: 0;
  bottom: 0;
  width: 1px;
}

.canvas-grid {
  position: absolute;
  inset: 0;
  background-image:
    linear-gradient(rgba(0, 0, 0, 0.05) 1px, transparent 1px),
    linear-gradient(90deg, rgba(0, 0, 0, 0.05) 1px, transparent 1px);
  background-size: 20px 20px;
  pointer-events: none;
}

.canvas-element {
  position: absolute;
  border: 2px solid #8b4513;
  border-radius: 6px;
  background: #fff;
  cursor: move;
  min-width: 50px;
  min-height: 30px;
  transition: border-color 0.2s ease;
}

.canvas-element.active {
  border-color: #d08036;
}

.element-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  background: #8b4513;
  color: #fff;
  padding: 0.3rem 0.6rem;
  font-size: 0.75rem;
  border-radius: 4px 4px 0 0;
}

.element-body {
  padding: 0.6rem;
  font-size: 0.85rem;
  color: #2c1810;
}

.remove {
  background: none;
  border: none;
  color: inherit;
  cursor: pointer;
  font-size: 1rem;
}

.preview-header {
  font-weight: bold;
  font-size: 1rem;
  line-height: 1.2;
  text-align: center;
}

.preview-text {
  display: flex;
  align-items: flex-start;
  width: 100%;
  height: 100%;
}

.text-preview-wrapper {
  display: flex;
  align-items: center;
  gap: 10px;
  width: 100%;
  height: 100%;
}

.text-preview-wrapper.multiline-mode {
  display: flex;
  flex-direction: column;
  gap: 6px;
  width: 100%;
  height: 100%;
  box-sizing: border-box;
}

.text-preview-wrapper:not(.multiline-mode) {
  display: flex;
  align-items: center;
  gap: 8px;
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
}

.text-preview-textarea {
  width: 100%;
  flex: 1;
  min-height: 40px;
  padding: 6px;
  border: 1px solid #ddd;
  border-radius: 4px;
  font-family: 'Kelly Slab', cursive;
  resize: vertical;
  box-sizing: border-box;
}

.text-preview-input {
  flex: 1;
  min-width: 0;
  padding: 6px;
  border: 1px solid #ddd;
  border-radius: 4px;
  font-family: 'Kelly Slab', cursive;
  width: 100%;
  box-sizing: border-box;
}


.element-body .preview-text {
  display: flex;
  width: 100%;
  height: 100%;
}

.preview-text label.text-label {
  font-size: 0.85rem;
  font-weight: bold;
  white-space: nowrap;
  flex-shrink: 0;
  transition: all 0.2s ease;
}

.preview-text input.text-preview-input {
  flex: 1;
  min-width: 0;
  padding: 0.35rem;
  border: 1px solid #ddd;
  border-radius: 4px;
  font-size: 0.85rem;
  width: 100%;
  box-sizing: border-box;
}

#preview-canvas .preview-text {
  display: flex;
  align-items: flex-start;
  width: 100%;
  height: 100%;
}

#preview-canvas .text-preview-wrapper {
  display: flex;
  align-items: center;
  gap: 10px;
  width: 100%;
  height: 100%;
}

#preview-canvas .preview-text label.text-label {
  font-size: 0.85rem;
  font-weight: bold;
  white-space: nowrap;
  flex-shrink: 0;
}

#preview-canvas .preview-text input.text-preview-input {
  flex: 1;
  min-width: 0;
  padding: 0.35rem;
  border: 1px solid #ddd;
  border-radius: 4px;
  font-size: 0.85rem;
  width: 100%;
  box-sizing: border-box;
}

.preview-image .image-placeholder {
  width: 100%;
  height: 100%;
  display: flex;
  align-items: center;
  justify-content: center;
  background: #f8f8f8;
  color: #666;
  position: relative;
  box-sizing: border-box;
}

.image-label {
  transition: opacity 0.3s ease;
  font-size: 14px;
  padding: 4px 8px;
  z-index: 1;
}

.preview .image-placeholder span,
#preview-canvas .image-placeholder span,
.preview-overlay .preview .image-placeholder span {
  display: none !important;
}

.canvas-element.no-labels .image-placeholder span {
  opacity: 1;
  color: #5a4638 !important;
}


.preview-overlay .preview .image-placeholder span {
  display: none !important;
}

.preview-image .image-placeholder::before,
.preview .image-placeholder::before,
#preview-canvas .image-placeholder::before,
.preview-overlay .preview .image-placeholder::before {
  display: none !important;
}

.preview .image-placeholder::before,
#preview-canvas .image-placeholder::before {
  content: none !important;
}

.image-placeholder::before {
  content: '📷 Изображение';
  color: #666;
  font-size: 14px;
}

.preview-table {
  width: 100%;
  height: 100%;
  display: flex;
  flex-direction: column;
  overflow: hidden;
  box-sizing: border-box;
}

.table-rows-container {
  width: 100%;
  height: 100%;
  display: flex;
  flex-direction: column;
  overflow: hidden;
}

.table-row {
  flex: 1 0 auto;
  display: grid;
  background: #ddd;
  border: 1px solid #ddd;
  min-height: 28px;
  box-sizing: border-box;
}

.table-cell {
  background: white;
  display: flex;
  align-items: center;
  padding: 0;
  border: 1px solid #ddd;
  box-sizing: border-box;
}

.table-input {
  width: 100%;
  height: 100%;
  border: none;
  font-family: 'Kelly Slab';
  font-size: 0.8rem;
  box-sizing: border-box;
  min-height: 28px;
  background: white;
}

#preview-canvas .preview-table {
  width: 100%;
  height: 100%;
  display: flex;
  flex-direction: column;
  overflow: hidden;
}

#preview-canvas .table-rows-container {
  width: 100%;
  height: 100%;
  display: flex;
  flex-direction: column;
  gap: 1px;
  overflow: hidden;
}

#preview-canvas .table-row {
  flex: 1 0 auto;
  display: grid;
  gap: 1px;
  background: #ddd;
  border: 1px solid #ddd;
  min-height: 28px;
  box-sizing: border-box;
}

#preview-canvas .table-cell {
  background: white;
  display: flex;
  align-items: center;
  padding: 0;
  border: 1px solid #ddd;
  box-sizing: border-box;
  overflow: hidden;
}

#preview-canvas .table-input {
  width: 100%;
  height: 100%;
  border: none;
  padding: 6px 8px;
  font-family: 'Kelly Slab';
  font-size: 0.8rem;
  box-sizing: border-box;
  min-height: 28px;
  background: white;
}

.element-body {
  padding: 8px;
  height: calc(95% - 16px) !important;
  box-sizing: border-box !important;
  overflow: hidden;
  display: flex;
  flex-direction: column;
}

.table-input:disabled {
  background: #f8f8f8;
  color: #666;
  cursor: default;
}

.table-input::placeholder {
  color: #999;
}

#preview-canvas .preview-table {
  width: 100%;
  height: 100%;
  display: flex;
  flex-direction: column;
}

#preview-canvas .table-grid {
  display: grid;
  gap: 1px;
  background: #ddd;
  border: 1px solid #ddd;
  height: calc(100% - 16px); 
  width: 99%;
  flex: 1;
}

#preview-canvas .table-cell {
  background: white;
  padding: 0;
  display: flex;
  align-items: stretch;
  min-height: 28px;
}

#preview-canvas .table-input {
  width: 100%;
  height: 100%;
  border: none;
  padding: 6px 8px;
  font-family: 'Kelly Slab';
  font-size: 0.8rem;
  box-sizing: border-box;
  min-height: 100%;
}

.element-body {
  padding: 8px;
  font-size: 0.85rem;
  color: #2c1810;
  height: calc(90% - 16px); 
  box-sizing: border-box;
}

.preview-checkbox label,
.preview-radio label {
  display: flex;
  align-items: center;
  gap: 0.5rem;
}

.preview-radio .radio-options {
  display: flex;
  flex-direction: column;
  gap: 0.3rem;
}

.preview-slider {
  display: flex;
  flex-direction: column;
  gap: 0.4rem;
}

.slider-label {
  font-weight: bold;
}

.slider-dots {
  display: flex;
  gap: 0.3rem;
  flex-wrap: wrap;
  align-items: center;
}

.slider-dots span {
  font-size: 1.2rem;
  line-height: 1;
  color: #d8cbb4;
  transition: color 0.2s ease;
  width: 16px;
  height: 16px;
  display: flex;
  align-items: center; 
  justify-content: center;
  line-height: 1;
}

.slider-dots span.filled {
  color: #8b4513;
  font-weight: bold;
}

.slider-dots span.empty {
  color: #d8cbb4;
  opacity: 0.6;
  font-size: 1.3rem;
  margin-top: -1px; 
}

.slider-value {
  font-size: 0.8rem;
  color: #666;
}

.resize-handle {
  position: absolute;
  bottom: -4px;
  right: -4px;
  width: 12px;
  height: 12px;
  border-radius: 50%;
  background: #8b4513;
  cursor: nwse-resize;
}

.properties-panel {
  background: #fff;
  padding: 1.5rem;
  overflow-y: auto;
}

.properties-panel h3 {
  margin-top: 0;
  color: #2c1810;
}

.properties-form {
  display: flex;
  flex-direction: column;
  gap: 0.85rem;
}

.properties-form label {
  display: flex;
  flex-direction: column;
  gap: 0.35rem;
  font-size: 0.85rem;
  color: #2c1810;
  font-weight: bold;
}

.properties-form input,
.properties-form select {
  padding: 0.45rem;
  border: 1px solid #ccc;
  border-radius: 4px;
  font-size: 0.85rem;
  font-family: 'Kelly Slab';
}

.checkbox {
  flex-direction: row;
  align-items: center;
  font-weight: normal;
  gap: 0.5rem;
}

.options {
  display: flex;
  flex-direction: column;
  gap: 0.5rem;
}

.option-row {
  display: flex;
  gap: 0.5rem;
}

.btn-option {
  width: 26px;
  height: 26px;
  border: none;
  border-radius: 4px;
  background: #dc3545;
  color: #fff;
  cursor: pointer;
  font-size: 1rem;
}

.preview-overlay {
  position: fixed;
  inset: 0;
  background: rgba(0, 0, 0, 0.5);
  display: flex;
  align-items: center;
  justify-content: center;
  padding: 2rem;
  z-index: 3000;
}

.preview-modal {
  background: #fff;
  padding: 1rem;
  border-radius: 8px;
  max-height: 100%;
  overflow: auto;
  box-shadow: 0 10px 30px rgba(0, 0, 0, 0.25);
}

.preview-actions {
  display: flex;
  justify-content: flex-end;
  gap: 0.75rem;
  margin-bottom: 1rem;
}

.preview .canvas-element {
  border-width: 1px;
  cursor: default;
}

@media (max-width: 1280px) {
  .editor-body {
    grid-template-columns: 200px 1fr 280px;
  }
}

@media (max-width: 960px) {
  .editor-header {
    flex-direction: column;
  }

  .title-block {
    max-width: 100%;
  }

  .actions {
    flex-direction: row;
    flex-wrap: wrap;
  }

  .btn-toggle {
    width: auto;
    margin-top: 0.75rem;
  }

  .editor-body {
    grid-template-columns: 1fr;
  }

  .canvas-panel {
    order: -1;
  }

  .no-labels .image-placeholder::before {
    content: none !important;
  }
}
</style>