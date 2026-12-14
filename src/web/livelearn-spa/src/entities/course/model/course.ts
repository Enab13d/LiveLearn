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
}

export interface CatalogPage {
  courses: readonly CatalogCourse[];
  pageNumber: number;
  pageSize: number;
  totalCount: number;
}
