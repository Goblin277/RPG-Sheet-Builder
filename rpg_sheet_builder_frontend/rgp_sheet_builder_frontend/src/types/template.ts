export type ElementKind =
  | 'header'
  | 'text'
  | 'image'
  | 'table'
  | 'checkbox'
  | 'radio'
  | 'select'
  | 'slider';

export interface TemplateElementResponse {
  id: number;
  elementTypeId: number;
  elementTypeName: string;
  x: number;
  y: number;
  width: number;
  height: number;
  properties: Record<string, unknown>;
}

export interface TemplateResponse {
  id: number;
  title: string;
  description: string | null;
  authorId: number | null;
  authorName: string | null;
  createdAt: string | null;
  exportUrl?: string | null;
  jsonSnapshot: string;
  elements: TemplateElementResponse[];
}

export interface TemplateExportElement {
  id: number;
  elementTypeId: number;
  elementTypeName: string;
  x: number;
  y: number;
  width: number;
  height: number;
  properties: unknown;
}

export interface TemplateExportModel {
  id: number;
  title: string;
  description?: string | null;
  authorId?: number | null;
  authorName?: string | null;
  createdAt?: string | null;
  elements: TemplateExportElement[];
}
