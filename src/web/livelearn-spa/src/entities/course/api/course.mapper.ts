import { CatalogPage, Category, CourseDetail, CourseSection, Lecture } from '../model/course';
import {
  CatalogItemDto,
  CategoryDto,
  CourseDetailDto,
  LectureDto,
  PagedResultDto,
  SectionDto,
} from './course.dto';

export function toCatalogPage(dto: PagedResultDto<CatalogItemDto>): CatalogPage {
  return {
    courses: dto.items.map((item) => ({
      id: item.id,
      tutorId: item.tutorId,
      categoryId: item.categoryId,
      title: item.title,
      thumbnailUrl: item.thumbnailUrl || null,
      price: item.price,
    })),
    pageNumber: dto.currentPage,
    pageSize: dto.pageSize,
    totalCount: dto.totalCount,
  };
}

export function toCourseDetail(dto: CourseDetailDto): CourseDetail {
  return {
    id: dto.id,
    tutorId: dto.tutorId,
    categoryId: dto.categoryId,
    categoryName: dto.categoryName,
    title: dto.title,
    description: dto.description,
    thumbnailUrl: dto.thumbnailUrl || null,
    price: dto.price,
    sections: dto.sections
      .filter((section) => !section.isArchived)
      .sort((a, b) => a.order - b.order)
      .map(toSection),
  };
}

export function toCategory(dto: CategoryDto): Category {
  return { id: dto.id, name: dto.name, slug: dto.slug };
}

function toSection(dto: SectionDto): CourseSection {
  return {
    id: dto.id,
    title: dto.title,
    lectures: dto.lectures
      .filter((lecture) => !lecture.isArchived)
      .sort((a, b) => a.order - b.order)
      .map(toLecture),
  };
}

function toLecture(dto: LectureDto): Lecture {
  return {
    id: dto.id,
    title: dto.title,
    type: dto.type,
    durationInSeconds: dto.durationInSeconds,
  };
}
