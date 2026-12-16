// Catalog's DTOs; it sends empty strings for fields the author hasn't filled in.
export interface CatalogItemDto {
  id: string;
  tutorId: string;
  categoryId: string;
  title: string;
  thumbnailUrl: string;
  price: number;
}

// A course as its owner sees it (`GET courses/mine`), any status.
export interface CourseDto {
  id: string;
  tutorId: string;
  categoryId: string;
  title: string;
  description: string;
  thumbnailUrl: string;
  price: number;
  status: 'Draft' | 'Published' | 'Archived';
}

// `GET courses/titles`: any course but drafts, archived included.
export interface CourseTitleDto {
  id: string;
  title: string;
  thumbnailUrl: string;
}

export interface PagedResultDto<T> {
  items: T[];
  currentPage: number;
  pageSize: number;
  totalCount: number;
}

export interface LectureDto {
  id: string;
  title: string;
  type: 'Video' | 'Article';
  order: number;
  durationInSeconds: number | null;
  isArchived: boolean;
}

export interface SectionTaskDto {
  sectionId: string;
  courseId: string;
  taskId: string;
  taskType: 'Quiz' | 'Homework';
  isArchived: boolean;
}

export interface SectionDto {
  id: string;
  title: string;
  order: number;
  lectures: LectureDto[];
  sectionTasks: SectionTaskDto[];
  isArchived: boolean;
}

export interface CourseDetailDto {
  id: string;
  tutorId: string;
  categoryId: string;
  categoryName: string;
  title: string;
  description: string;
  thumbnailUrl: string;
  price: number;
  status: 'Draft' | 'Published' | 'Archived';
  sections: SectionDto[];
}

export interface LectureContentDto {
  id: string;
  title: string;
  description: string;
  type: 'Video' | 'Article';
  order: number;
  durationInSeconds: number | null;
  // null until the owner has requested an upload
  videoId: string | null;
}

export interface CategoryDto {
  id: string;
  name: string;
  slug: string;
}
