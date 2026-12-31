import { ChangeDetectionStrategy, Component, inject, input, output, signal } from '@angular/core';
import { AdminService } from '../../core/admin/admin.service';
import { Button } from '../../shared/ui/button';
import { Alert } from '../../shared/ui/feedback';
import { Field, Input } from '../../shared/ui/field';
import { CatalogImage } from '../../shared/ui/catalog-image';

export interface AdminGalleryImage {
  readonly url: string;
  readonly altText: string;
  readonly displayOrder: number;
  readonly isPrimary: boolean;
  readonly isBanner?: boolean;
}

@Component({
  selector: 'jp-admin-image-gallery',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Button, Field, Input, Alert, CatalogImage],
  template: `
    <section class="admin-gallery" [class.admin-gallery--readonly]="readonly()">
      @if (!readonly()) {
        <div class="admin-gallery__toolbar">
          <input #fileInput type="file" class="admin-gallery__file" accept="image/jpeg,image/png,image/webp" multiple (change)="onFilesSelected($event)" [disabled]="uploading()" />
          <button jpButton type="button" variant="secondary" size="sm" [loading]="uploading()" (click)="fileInput.click()">Upload images</button>
          @if (showBannerFlag()) {
            <p class="jp-small jp-muted">Mark one image as primary (thumbnail) and optionally one as banner (hero).</p>
          } @else {
            <p class="jp-small jp-muted">Mark one image as primary for product cards.</p>
          }
        </div>
      }
      @if (uploadError()) {
        <jp-alert tone="danger" [heading]="uploadError()!" />
      }
      @if (images().length === 0) {
        <p class="jp-small jp-muted">
          @if (readonly()) {
            No images on this product.
          } @else {
            No images yet. Upload JPEG, PNG, or WebP (max 5 MB each).
          }
        </p>
      }
      <ul class="admin-gallery__list">
        @for (img of images(); track $index; let i = $index) {
          <li class="admin-gallery__item">
            <jp-catalog-image class="admin-gallery__thumb" [src]="img.url" [width]="96" [height]="96" [alt]="img.altText" />
            @if (readonly()) {
              <div>
                @if (img.altText) {
                  <p class="jp-small">{{ img.altText }}</p>
                }
                @if (img.isPrimary) {
                  <p class="jp-small jp-muted">Primary thumbnail</p>
                }
                @if (showBannerFlag() && img.isBanner) {
                  <p class="jp-small jp-muted">Banner image</p>
                }
              </div>
            } @else {
              <jp-field label="Alt text">
                <input jpInput [value]="img.altText" (input)="patchAlt(i, $event)" />
              </jp-field>
              <label class="jp-small">
                <input type="radio" name="primary-{{ uid }}" [checked]="img.isPrimary" (change)="setPrimary(i)" />
                Primary
              </label>
              @if (showBannerFlag()) {
                <label class="jp-small">
                  <input type="checkbox" [checked]="img.isBanner ?? false" (change)="toggleBanner(i, $event)" />
                  Banner
                </label>
              }
              <button jpButton type="button" variant="ghost" size="sm" (click)="remove(i)">Remove</button>
            }
          </li>
        }
      </ul>
    </section>
  `,
  styles: `
    .admin-gallery__toolbar {
      display: flex;
      flex-direction: column;
      gap: var(--jp-space-3);
      margin-bottom: var(--jp-space-4);
    }
    .admin-gallery__file {
      display: none;
    }
    .admin-gallery__list {
      list-style: none;
      margin: 0;
      padding: 0;
      display: flex;
      flex-direction: column;
      gap: var(--jp-space-4);
    }
    .admin-gallery__item {
      display: grid;
      grid-template-columns: 96px 1fr auto;
      gap: var(--jp-space-3);
      align-items: start;
      padding: var(--jp-space-3);
      border: 1px solid var(--jp-color-border);
      border-radius: var(--jp-radius-md);
    }
    .admin-gallery__thumb {
      width: 96px;
      height: 96px;
      border-radius: var(--jp-radius-sm);
    }
    .admin-gallery--readonly .admin-gallery__item {
      grid-template-columns: 96px 1fr;
    }
  `,
})
export class AdminImageGallery {
  private readonly admin = inject(AdminService);
  protected readonly uid = crypto.randomUUID();

  readonly images = input.required<readonly AdminGalleryImage[]>();
  readonly showBannerFlag = input(false);
  readonly readonly = input(false);
  readonly imagesChange = output<readonly AdminGalleryImage[]>();

  protected readonly uploading = signal(false);
  protected readonly uploadError = signal<string | null>(null);

  protected onFilesSelected(event: Event): void {
    if (this.readonly()) {
      return;
    }
    const input = event.target as HTMLInputElement;
    const files = input.files;
    if (!files?.length) {
      return;
    }

    this.uploading.set(true);
    this.uploadError.set(null);
    const queue = Array.from(files);
    void this.uploadQueue(queue).finally(() => {
      this.uploading.set(false);
      input.value = '';
    });
  }

  private async uploadQueue(files: File[]): Promise<void> {
    let next = [...this.images()];
    for (const file of files) {
      try {
        const result = await new Promise<{ url: string; blobName: string }>((resolve, reject) => {
          this.admin.uploadCatalogImage(file).subscribe({
            next: (r) => resolve(r),
            error: (err) => reject(err),
          });
        });
        const imageUrl = result.blobName?.trim() || result.url;
        next = [
          ...next,
          {
            url: imageUrl,
            altText: file.name.replace(/\.[^.]+$/, ''),
            displayOrder: next.length,
            isPrimary: next.length === 0,
            isBanner: false,
          },
        ];
      } catch {
        this.uploadError.set('One or more uploads failed. Check Azure Blob / Azurite is running.');
        break;
      }
    }

    this.imagesChange.emit(next);
  }

  protected patchAlt(index: number, event: Event): void {
    if (this.readonly()) {
      return;
    }
    const value = (event.target as HTMLInputElement).value;
    const next = this.images().map((img, i) => (i === index ? { ...img, altText: value } : img));
    this.imagesChange.emit(next);
  }

  protected setPrimary(index: number): void {
    if (this.readonly()) {
      return;
    }
    const next = this.images().map((img, i) => ({ ...img, isPrimary: i === index }));
    this.imagesChange.emit(next);
  }

  protected toggleBanner(index: number, event: Event): void {
    if (this.readonly()) {
      return;
    }
    const checked = (event.target as HTMLInputElement).checked;
    const next = this.images().map((img, i) => (i === index ? { ...img, isBanner: checked } : img));
    this.imagesChange.emit(next);
  }

  protected remove(index: number): void {
    if (this.readonly()) {
      return;
    }
    const next = this.images().filter((_, i) => i !== index).map((img, i) => ({ ...img, displayOrder: i }));
    this.imagesChange.emit(next);
  }
}