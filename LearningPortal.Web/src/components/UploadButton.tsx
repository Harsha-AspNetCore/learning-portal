import { useRef, useState, type ChangeEvent } from 'react'
import { uploadCourseFile } from '../api/courseFiles.ts'

interface UploadButtonProps {
  courseId: number
  onUploaded: (blobName: string) => void
}

// Lets an instructor choose a video or a file, uploads it, and shows its progress.
// When the upload is done, the Files panel shows the file as Processing, until the portal has registered it.
export default function UploadButton({ courseId, onUploaded }: UploadButtonProps) {
  const input = useRef<HTMLInputElement>(null)
  const [percent, setPercent] = useState<number | null>(null)
  const [error, setError] = useState<string | null>(null)

  async function upload(event: ChangeEvent<HTMLInputElement>) {
    const file = event.target.files?.[0]
    event.target.value = ''
    if (!file) {
      return
    }

    setError(null)
    setPercent(0)
    try {
      const link = await uploadCourseFile(courseId, file, setPercent)
      onUploaded(link.blobName)
    } catch (uploadError) {
      setError(uploadError instanceof Error ? uploadError.message : 'The upload failed.')
    } finally {
      setPercent(null)
    }
  }

  return (
    <div className="upload">
      <input ref={input} type="file" accept=".mp4,.pdf,.zip" hidden onChange={upload} />
      <button type="button" className="primary" disabled={percent !== null} onClick={() => input.current?.click()}>
        Upload file
      </button>
      {percent !== null && (
        <div className="upload-progress">
          <progress value={percent} max={100} />
          <span>{percent}%</span>
        </div>
      )}
      {error !== null && <p role="alert">{error}</p>}
    </div>
  )
}
