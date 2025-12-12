import { defineStore } from 'pinia';
import type { TemplateExportModel } from '../types/template';

type ImportState = {
  template: TemplateExportModel | null;
};

function cloneTemplate(template: TemplateExportModel): TemplateExportModel {
  return JSON.parse(JSON.stringify(template)) as TemplateExportModel;
}

export const useTemplateImportStore = defineStore('templateImport', {
  state: (): ImportState => ({
    template: null
  }),
  actions: {
    setTemplate(template: TemplateExportModel) {
      this.template = cloneTemplate(template);
    },
    clear() {
      this.template = null;
    }
  }
});
