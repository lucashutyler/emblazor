import { sendAction } from './action.js';

export const IMAGE_TYPES = 'image/png,image/jpeg,image/gif,image/webp,image/avif';

const TIMEOUT = 30000;

export function imagesIn(files) {
    return files.filter(file => IMAGE_TYPES.split(',').includes(file.type));
}

/** Uploads an image for a document. Resolves to `{ image }`, or to `{ error }`, which may be empty. */
export async function uploadImage(form, documentId, file) {
    const result = await sendAction(form, { 'k.action': 'image', 'k.doc': documentId }, { quiet: true, files: [['k.image', file]], timeout: TIMEOUT, followRedirect: false, recoverToken: true });
    return result.ok && result.data?.source ? { image: { source: result.data.source, alt: file.name.replace(/\.\w+$/, '') } } : { error: result.error };
}
