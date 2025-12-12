export interface CharacterSheetResponse {
  id: number;
  title: string;
  templateId: number | null;
  templateName: string | null;
  ownerId: number | null;
  ownerName: string | null;
  system: string | null;
  sheetData: Record<string, unknown>;
  createdAt: string | null;
  updatedAt: string | null;
  jsonSnapshot?: string | null;
}

export interface CharacterSheetExportModel {
  id: number;
  title: string;
  templateId: number | null;
  templateName: string | null;
  ownerId: number | null;
  ownerName: string | null;
  system: string | null;
  createdAt: string | null;
  updatedAt: string | null;
  fields: Record<string, unknown>;
}
