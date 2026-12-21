// What the archive dialog asks about.
export type ArchiveItemDialogData =
  | { kind: 'course' | 'section' | 'lecture'; title: string }
  // tasks have no title in Catalog: the section's title, and the task's type
  | { kind: 'task'; title: string; taskType: 'Quiz' | 'Homework' };
