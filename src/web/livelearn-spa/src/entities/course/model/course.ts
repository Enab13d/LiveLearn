// Course as listed in the catalog.
export interface CatalogCourse {
  id: string;
  tutorId: string;
  categoryId: string;
  title: string;
  // null when the author hasn't set one
  thumbnailUrl: string | null;
  // USD; 0 is a free course
  price: number;
}

// Names a course by id where only the id is known, e.g. cart and order rows; archived courses too.
export interface CourseTitle {
  id: string;
  title: string;
  thumbnailUrl: string | null;
}

export interface CourseDetail {
  id: string;
  tutorId: string;
  categoryId: string;
  categoryName: string;
  title: string;
  description: string;
  thumbnailUrl: string | null;
  price: number;
  // archived sections and lectures are left out, the rest in display order
  sections: readonly CourseSection[];
}

export interface CourseSection {
  id: string;
  title: string;
  lectures: readonly Lecture[];
}

export interface Lecture {
  id: string;
  title: string;
  type: 'Video' | 'Article';
  // null for articles and for videos still processing
  durationInSeconds: number | null;
}

// A course as its learner (or its owner, as a preview) works through it. Catalog already picks what
// the user may see: for a student that includes items archived after they enrolled, so `isArchived`
// is only meaningful in the owner's preview.
export interface LearningOutline {
  id: string;
  title: string;
  // in display order
  sections: readonly LearningSection[];
}

export interface LearningSection {
  id: string;
  title: string;
  isArchived: boolean;
  lectures: readonly LearningLecture[];
  // tasks have no order of their own, they follow the section's lectures
  tasks: readonly SectionTask[];
}

export interface LearningLecture extends Lecture {
  isArchived: boolean;
}

// Tasks carry no title in Catalog; Assessment owns their content.
export interface SectionTask {
  id: string;
  type: 'Quiz' | 'Homework';
  isArchived: boolean;
}

export interface LectureRef {
  courseId: string;
  sectionId: string;
  lectureId: string;
}

export interface LectureContent {
  id: string;
  title: string;
  // the article body for articles, a summary for videos
  description: string;
  type: 'Video' | 'Article';
  durationInSeconds: number | null;
  // false for a video lecture whose owner hasn't requested an upload yet
  hasVideo: boolean;
}

export interface Category {
  id: string;
  name: string;
  slug: string;
}

export interface CatalogFilter {
  pageNumber: number;
  pageSize: number;
  query?: string;
  categoryId?: string;
  maxPrice?: number;
  /** Only this author's courses. */
  tutorId?: string;
}

export type CourseStatus = 'Draft' | 'Published' | 'Archived';

// A course as its owner manages it: the current structure, archived items included (flagged).
export interface ManagedCourse {
  id: string;
  title: string;
  status: CourseStatus;
  // in display order
  sections: readonly ManagedSection[];
}

export interface ManagedSection {
  id: string;
  title: string;
  isArchived: boolean;
  // in display order
  lectures: readonly LearningLecture[];
  // Every link ever made, unassigned ones flagged: a task unassigned and assigned again shows twice
  tasks: readonly SectionTask[];
}

// One of the signed-in author's own courses, in any status.
export interface AuthoredCourse {
  id: string;
  title: string;
  // USD; 0 is a free course
  price: number;
  status: CourseStatus;
}

export interface AuthoredCoursePage {
  courses: readonly AuthoredCourse[];
  pageNumber: number;
  pageSize: number;
  totalCount: number;
}

export interface CatalogPage {
  courses: readonly CatalogCourse[];
  pageNumber: number;
  pageSize: number;
  totalCount: number;
}
