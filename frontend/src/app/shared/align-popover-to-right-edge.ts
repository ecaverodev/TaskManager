import { Popover } from 'primeng/popover';

const MIN_DISTANCE_FROM_VIEWPORT_LEFT_PX = 8;
const ARROW_HALF_WIDTH_PX                = 10;
const PRIMENG_ARROW_LEFT_OFFSET_VARIABLE = '--p-popover-arrow-left';

export function alignPopoverToRightEdge(popover: Popover, anchor: HTMLElement): void {
  const popoverElement = popover.container as HTMLElement | undefined;
  if (!popoverElement) return;
  const anchorBounds = anchor.getBoundingClientRect();
  const popoverLeft = Math.max(
    MIN_DISTANCE_FROM_VIEWPORT_LEFT_PX,
    anchorBounds.right + window.scrollX - popoverElement.offsetWidth,
  );
  popoverElement.style.left = `${popoverLeft}px`;
  const anchorCenter = anchorBounds.left + anchorBounds.width / 2 + window.scrollX;
  const arrowLeft = anchorCenter - popoverLeft - ARROW_HALF_WIDTH_PX;
  popoverElement.style.setProperty(PRIMENG_ARROW_LEFT_OFFSET_VARIABLE, `${arrowLeft}px`);
}
