// The section a task is assigned to. The dialog closes with the assigned TaskSummary, or nothing.
export interface AssignTaskDialogData {
  courseId: string;
  sectionId: string;
  sectionTitle: string;
  // the course's actively assigned tasks: Catalog allows a task once per course
  assignedTaskIds: readonly string[];
}
