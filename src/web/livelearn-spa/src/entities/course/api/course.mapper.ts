import {
  AuthoredCoursePage,
  CatalogPage,
  Category,
  CourseDetail,
  CourseSection,
  CourseTitle,
  Lecture,
  LearningOutline,
  LectureContent,
  ManagedCourse,
  SectionTask,
} from '../model/course';
import {
  CatalogItemDto,
  CategoryDto,
  CourseDetailDto,
  CourseDto,
  CourseTitleDto,
  LectureContentDto,
  LectureDto,
  PagedResultDto,
  SectionDto,
  SectionTaskDto,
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

export function toCourseTitle(dto: CourseTitleDto): CourseTitle {
  return { id: dto.id, title: dto.title, thumbnailUrl: dto.thumbnailUrl || null };
}

export function toAuthoredCoursePage(dto: PagedResultDto<CourseDto>): AuthoredCoursePage {
  return {
    courses: dto.items.map((item) => ({
      id: item.id,
      title: item.title,
      price: item.price,
      status: item.status,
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

// No archived filter here, unlike toCourseDetail: for a student Catalog returns exactly the enrolled
// revision, which can include items archived since (flagged), and those stay part of the course.
export function toLearningOutline(dto: CourseDetailDto): LearningOutline {
  return {
    id: dto.id,
    title: dto.title,
    sections: [...dto.sections]
      .sort((a, b) => a.order - b.order)
      .map((section) => ({
        id: section.id,
        title: section.title,
        isArchived: section.isArchived,
        lectures: [...section.lectures]
          .sort((a, b) => a.order - b.order)
          .map((lecture) => ({ ...toLecture(lecture), isArchived: lecture.isArchived })),
        tasks: section.sectionTasks.map(toSectionTask),
      })),
  };
}

// For the owner Catalog returns the current revision with archived items flagged; all are kept.
export function toManagedCourse(dto: CourseDetailDto): ManagedCourse {
  return {
    id: dto.id,
    title: dto.title,
    status: dto.status,
    sections: [...dto.sections]
      .sort((a, b) => a.order - b.order)
      .map((section) => ({
        id: section.id,
        title: section.title,
        isArchived: section.isArchived,
        lectures: [...section.lectures]
          .sort((a, b) => a.order - b.order)
          .map((lecture) => ({ ...toLecture(lecture), isArchived: lecture.isArchived })),
        tasks: section.sectionTasks.map(toSectionTask),
      })),
  };
}

function toSectionTask(dto: SectionTaskDto): SectionTask {
  return { id: dto.taskId, type: dto.taskType, isArchived: dto.isArchived };
}

export function toLectureContent(dto: LectureContentDto): LectureContent {
  return {
    id: dto.id,
    title: dto.title,
    description: dto.description,
    type: dto.type,
    durationInSeconds: dto.durationInSeconds,
    hasVideo: dto.videoId !== null,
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
