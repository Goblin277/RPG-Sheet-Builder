import { defineStore } from 'pinia';
import type { CharacterSheetExportModel } from '../types/character';

type ImportState = {
  character: CharacterSheetExportModel | null;
};

function cloneCharacter(template: CharacterSheetExportModel): CharacterSheetExportModel {
  return JSON.parse(JSON.stringify(template)) as CharacterSheetExportModel;
}

export const useCharacterImportStore = defineStore('characterImport', {
  state: (): ImportState => ({
    character: null
  }),
  actions: {
    setCharacter(character: CharacterSheetExportModel) {
      this.character = cloneCharacter(character);
    },
    clear() {
      this.character = null;
    }
  }
});
