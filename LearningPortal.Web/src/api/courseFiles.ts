import { BlockBlobClient } from '@azure/storage-blob'
import { postJson } from './apiClient.ts'
import type { UploadLink } from './types.ts'

// Uploads one course file straight to Blob Storage, with the short-lived link that our API signs.
// There's no confirm call: the function app registers the file from its blob event.
export async function uploadCourseFile(
  courseId: number,
  file: File,
  onProgress: (percent: number) => void,
): Promise<UploadLink> {
  const link = await postJson<UploadLink>(`/api/staff/courses/${courseId}/files/upload-url`, {
    fileName: file.name,
    contentType: file.type,
    sizeBytes: file.size,
  })

  const blobClient = new BlockBlobClient(link.uploadUrl)

  await blobClient.uploadData(file, {
    blobHTTPHeaders: { blobContentType: file.type },
    onProgress: (progress) => onProgress(Math.round((progress.loadedBytes * 100) / file.size)),
    // A big video goes up in blocks of eight megabytes, four at a time. A failed block is sent again on its own.
    blockSize: 8 * 1024 * 1024,
    concurrency: 4,
  })

  return link
}
