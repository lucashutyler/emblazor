// Blazor loads this JS initializer automatically on every page that includes blazor.web.js, which is how
// the runtime survives enhanced navigation (scripts inserted by enhanced navigation never execute).
export async function afterWebStarted(blazor) {
    const { attachBlazor } = await import('./emblazor.js');
    attachBlazor(blazor);
}
