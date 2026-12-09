/** Output of the capture component: the images and how they were taken (Camera, Video, Upload, Scanner). */
export interface BiometricCaptured {
  images: Blob[];
  source: string;
}
