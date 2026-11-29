import { Drawer } from 'primeng/drawer';

const WAIT_FOR_PRIMENG_BACKDROP_FADE_OUT_MS = 400;

export function releaseDrawerBackdrop(drawer: Drawer | undefined): void {
  if (!drawer) return;
  const emitVisibleChange = false;
  drawer.hide(emitVisibleChange);
  setTimeout(() => removeBackdropLeftBehind(drawer), WAIT_FOR_PRIMENG_BACKDROP_FADE_OUT_MS);
}

function removeBackdropLeftBehind(drawer: Drawer): void {
  if (drawer.mask) drawer.destroyModal();
}
