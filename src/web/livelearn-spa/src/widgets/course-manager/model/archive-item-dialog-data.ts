// What the archive dialog asks about.
export type ArchiveItemDialogData =
  | { kind: 'course' | 'section' | 'lecture'; title: string }
  // Catalog's tasks have no title: Assessment's, unless it hasn't loaded
  | { kind: 'task'; title?: string; taskType: 'Quiz' | 'Homework'; sectionTitle: string };
