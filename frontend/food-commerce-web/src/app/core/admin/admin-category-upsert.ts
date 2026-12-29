import { AdminCategoryDetail, UpsertAdminCategoryRequest, UpsertAdminCategoryImageRequest } from './admin.models';
import { AdminGalleryImage } from '../../features/admin/admin-image-gallery';

export function galleryToCategoryImages(images: readonly AdminGalleryImage[]): UpsertAdminCategoryImageRequest[] {
  return images.map((img, index) => ({
    url: img.url,
    altText: img.altText,
    width: 800,
    height: 800,
    displayOrder: index,
    isPrimary: img.isPrimary,
    isBanner: img.isBanner ?? false,
  }));
}

export function toUpsertCategoryRequest(
  detail: AdminCategoryDetail,
  overrides: Partial<UpsertAdminCategoryRequest> = {},
): UpsertAdminCategoryRequest {
  return {
    name: detail.name,
    slug: detail.slug,
    description: detail.description,
    parentCategoryId: detail.parentCategoryId,
    displayOrder: detail.displayOrder,
    isActive: detail.isActive,
    isVisible: detail.isVisible,
    showInNavigation: detail.showInNavigation,
    imageUrl: detail.imageUrl,
    bannerImageUrl: detail.bannerImageUrl,
    seoTitle: detail.seoTitle,
    seoDescription: detail.seoDescription,
    seoKeywords: detail.seoKeywords,
    images: detail.images.map((i) => ({
      id: i.id,
      url: i.url,
      altText: i.altText,
      width: i.width,
      height: i.height,
      displayOrder: i.displayOrder,
      isPrimary: i.isPrimary,
      isBanner: i.isBanner,
    })),
    ...overrides,
  };
}