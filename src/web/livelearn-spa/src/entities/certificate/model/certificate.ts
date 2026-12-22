// One of the signed-in student's certificates: the course title as it was when issued.
export interface Certificate {
  id: string;
  courseId: string;
  courseTitle: string;
  issuedAt: string;
}
