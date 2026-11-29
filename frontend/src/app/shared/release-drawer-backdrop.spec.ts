import { Drawer } from 'primeng/drawer';
import { releaseDrawerBackdrop } from './release-drawer-backdrop';

describe('releaseDrawerBackdrop', () => {
  const afterFadeOutMs = 400;

  beforeEach(() => jasmine.clock().install());
  afterEach(() => jasmine.clock().uninstall());

  function fakeDrawerWithBackdrop(backdrop: HTMLElement | null) {
    return { mask: backdrop, hide: jasmine.createSpy('hide'), destroyModal: jasmine.createSpy('destroyModal') };
  }

  it("runs the drawer's own close clean-up", () => {
    const drawer = fakeDrawerWithBackdrop(null);
    releaseDrawerBackdrop(drawer as unknown as Drawer);
    expect(drawer.hide).toHaveBeenCalledOnceWith(false);
  });

  it('removes a backdrop that is still there after the fade-out (e.g. "reduce motion" is on)', () => {
    const drawer = fakeDrawerWithBackdrop(document.createElement('div'));
    releaseDrawerBackdrop(drawer as unknown as Drawer);

    expect(drawer.destroyModal).not.toHaveBeenCalled();
    jasmine.clock().tick(afterFadeOutMs);
    expect(drawer.destroyModal).toHaveBeenCalledTimes(1);
  });

  it('does nothing more when the backdrop already went away', () => {
    const drawer = fakeDrawerWithBackdrop(null);
    releaseDrawerBackdrop(drawer as unknown as Drawer);
    jasmine.clock().tick(afterFadeOutMs);
    expect(drawer.destroyModal).not.toHaveBeenCalled();
  });

  it('accepts a drawer that is not rendered yet', () => {
    expect(() => releaseDrawerBackdrop(undefined)).not.toThrow();
  });
});
