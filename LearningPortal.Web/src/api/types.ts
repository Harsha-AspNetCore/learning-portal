// The shapes of the API's responses.

export interface CourseSummary {
  id: number
  title: string
  summary: string
  instructorName: string | null
  lessonCount: number
  averageRating: number | null
  reviewCount: number
}

export interface Lesson {
  id: number
  number: number
  title: string
  minutes: number
}

export interface CourseDetails {
  id: number
  title: string
  summary: string
  instructorName: string | null
  seats: number
  freeSeats: number
  lessons: Lesson[]
  averageRating: number | null
  reviewCount: number
}

export interface CourseFile {
  id: number
  blobName: string
  fileName: string
  contentType: string
  sizeBytes: number
  registeredAt: string
}

export interface Enrollment {
  id: number
  courseId: number
  status: string
}

export interface MyEnrollment {
  id: number
  courseId: number
  courseTitle: string
  status: string
  createdAt: string
  completedAt: string | null
}

export interface StaffCourse {
  id: number
  title: string
  summary: string
  status: string
  seats: number
  lessonCount: number
}

export interface PendingEnrollment {
  id: number
  studentName: string
  courseTitle: string
  createdAt: string
}

export interface UploadLink {
  uploadUrl: string
  blobName: string
  expiresOn: string
}

export interface Progress {
  enrolled: boolean
  completedLessonIds: number[]
  completedAt: string | null
}

export interface Review {
  id: string
  courseId: number
  rating: number
  comment: string | null
  createdAt: string
}
