import { Component, ElementRef, OnDestroy, computed, effect, input, output, signal, viewChild } from '@angular/core';
import { biometricModality } from '../../core/models';
import { TranslatePipe, tk } from '../../core/i18n';
import { BiometricCaptured } from '../biometric-captured';

/**
 * Captures a biometric sample in the browser: a short burst of camera frames (face, iris, ear, palm, gait) or image
 * files from a scanner (fingerprint, veins, retina). The images go to the server as they are; templates are made there.
 * Nothing is stored in the browser.
 */
@Component({
  selector: 'nx-biometric-capture',
  imports: [TranslatePipe],
  templateUrl: './biometric-capture.html',
  styleUrl: './biometric-capture.scss',
})
export class BiometricCapture implements OnDestroy {
  /** Modality slug (face, fingerprint, …). */
  readonly modality = input.required<string>();
  /** Label of the capture button. */
  readonly action = input<string>(tk('Capture'));
  readonly disabled = input(false);
  readonly captured = output<BiometricCaptured>();
  readonly cancelled = output<void>();

  protected readonly info = computed(() => biometricModality(this.modality()));
  protected readonly cameraOn = signal(false);
  protected readonly capturing = signal(false);
  protected readonly cameraError = signal<string | null>(null);
  protected readonly cameraSupported = typeof navigator !== 'undefined' && !!navigator.mediaDevices?.getUserMedia;

  private readonly video = viewChild<ElementRef<HTMLVideoElement>>('video');
  private stream: MediaStream | null = null;

  constructor() {
    // The <video> appears once cameraOn renders it: attach the stream then.
    effect(() => {
      const el = this.video()?.nativeElement;
      if (el && this.cameraOn() && this.stream && el.srcObject !== this.stream) {
        el.srcObject = this.stream;
        void el.play().catch(() => undefined);
      }
    });
  }

  async start(): Promise<void> {
    this.cameraError.set(null);
    try {
      this.stream = await navigator.mediaDevices.getUserMedia({
        video: { facingMode: this.info().facing, width: { ideal: 1280 }, height: { ideal: 720 } },
        audio: false,
      });
      this.cameraOn.set(true);
    } catch (err) {
      this.cameraError.set(
        err instanceof DOMException && err.name === 'NotAllowedError'
          ? tk('Camera access was denied. Allow it in the browser, or upload an image instead.')
          : tk('No camera is available. Upload an image instead.'),
      );
    }
  }

  async capture(): Promise<void> {
    const el = this.video()?.nativeElement;
    if (!el || !el.videoWidth) return;
    this.capturing.set(true);
    try {
      const frames: Blob[] = [];
      const count = this.info().frames;
      // Gait needs motion: frames ~120 ms apart; other modalities a short burst to pick the sharpest.
      const interval = count > 4 ? 120 : 250;
      for (let i = 0; i < count; i++) {
        frames.push(await this.grab(el));
        if (i < count - 1) await new Promise(r => setTimeout(r, interval));
      }
      this.stop();
      this.captured.emit({ images: frames, source: count > 4 ? 'Video' : 'Camera' });
    } finally {
      this.capturing.set(false);
    }
  }

  protected upload(event: Event): void {
    const input = event.target as HTMLInputElement;
    const files = Array.from(input.files ?? []).slice(0, 32);
    input.value = '';
    if (!files.length) return;
    this.stop();
    this.captured.emit({ images: files, source: this.info().camera ? 'Upload' : 'Scanner' });
  }

  protected cancel(): void {
    this.stop();
    this.cancelled.emit();
  }

  stop(): void {
    this.stream?.getTracks().forEach(t => t.stop());
    this.stream = null;
    this.cameraOn.set(false);
  }

  ngOnDestroy(): void {
    this.stop();
  }

  private grab(el: HTMLVideoElement): Promise<Blob> {
    const canvas = document.createElement('canvas');
    canvas.width = el.videoWidth;
    canvas.height = el.videoHeight;
    canvas.getContext('2d')!.drawImage(el, 0, 0);
    return new Promise((resolve, reject) =>
      canvas.toBlob(b => (b ? resolve(b) : reject(new Error('capture failed'))), 'image/jpeg', 0.92),
    );
  }
}
