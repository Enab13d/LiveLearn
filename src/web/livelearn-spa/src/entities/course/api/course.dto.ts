// Catalog's DTOs; it sends empty strings for fields the author hasn't filled in.
export interface CatalogItemDto {
  id: string;
  tutorId: string;
  categoryId: string;
  title: string;
  thumbnailUrl: string;
  price: number;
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

export interface SectionDto {
  id: string;
  title: string;
  order: number;
  lectures: LectureDto[];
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
  sections: SectionDto[];
}

export interface CategoryDto {
  id: string;
  name: string;
  slug: string;
}
