import { useCallback, useEffect, useState } from 'react'
import { ApiError, errorText, getJson } from '../api/apiClient.ts'
import type { CourseFile } from '../api/types.ts'
import { formatSize } from '../format.ts'
import UploadButton from './UploadButton.tsx'

interface FilesPanelProps {
  courseId: number
  canUpload: boolean
}

// A course's registered files. The staff page adds the Upload file button.
export default function FilesPanel({ courseId, canUpload }: FilesPanelProps) {
  const [files, setFiles] = useState<CourseFile[] | null>(null)
  const [error, setError] = useState<string | null>(null)
  // The blob names of the uploads that the portal hasn't registered yet.
  const [processing, setProcessing] = useState<string[]>([])

  const load = useCallback(async () => {
    try {
      const list = await getJson<CourseFile[]>(`/api/courses/${courseId}/files`)
      setFiles(list)
      setProcessing((names) => names.filter((name) => !list.some((file) => file.blobName === name)))
      setError(null)
    } catch (loadError) {
      if (loadError instanceof ApiError && loadError.status === 401) {
        setError('Sign in to see the files of this course.')
      } else {
        setError(errorText("Couldn't load the files.", loadError))
      }
    }
  }, [courseId])

  useEffect(() => {
    load()
  }, [load])

  // While an upload waits to be registered, the panel loads the list again every two seconds.
  useEffect(() => {
    if (processing.length === 0) {
      return
    }
    const timer = setInterval(load, 2000)
    return () => clearInterval(timer)
  }, [processing.length, load])

  function uploaded(blobName: string) {
    setProcessing((names) => [...names, blobName])
  }

  return (
    <div className="panel files-panel">
      <div className="panel-head">
        <h2>Files</h2>
        {canUpload && <UploadButton courseId={courseId} onUploaded={uploaded} />}
      </div>
      {error !== null && <p role="alert">{error}</p>}
      {files === null && error === null && <p className="muted">Loading the files...</p>}
      {files !== null && files.length === 0 && processing.length === 0 && <p className="muted">No files yet.</p>}
      {files !== null && (files.length > 0 || processing.length > 0) && (
        <ul className="file-list">
          {files.map((file) => (
            <li key={file.id}>
              <span>{file.fileName}</span>
              <span className="muted">
                {formatSize(file.sizeBytes)}, {file.contentType}
              </span>
            </li>
          ))}
          {processing.map((blobName) => (
            <li key={blobName}>
              <span>{blobName.split('/').pop()}</span>
              <span className="status status-pending">Processing</span>
            </li>
          ))}
        </ul>
      )}
    </div>
  )
}
