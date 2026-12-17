import { DOCUMENT } from '@angular/common';
import { DestroyRef, Injectable, inject } from '@angular/core';

/**
 * Hỗ trợ kéo thay đổi kích thước (resize) toàn cục cho:
 * - Cột bảng (`<th>` trong `nz-table` và `table.bang` / `.luoi`)
 * - Ngăn kéo (`nz-drawer` / `.ant-drawer-content-wrapper`)
 * - Hộp thoại (`nz-modal` / `.ant-modal`)
 * - Thanh bên điều hướng (`.ant-layout-sider`) và khung tách (`aside.cho`)
 */
@Injectable({ providedIn: 'root' })
export class ResizeManagerService {
  private readonly doc = inject(DOCUMENT);
  private readonly destroyRef = inject(DestroyRef);
  private rafPending = false;

  constructor() {
    if (typeof window === 'undefined' || typeof MutationObserver === 'undefined') {
      return;
    }

    const observer = new MutationObserver(() => this.scheduleScan());
    observer.observe(this.doc.body, { childList: true, subtree: true });
    this.scheduleScan();

    this.destroyRef.onDestroy(() => observer.disconnect());
  }

  private scheduleScan(): void {
    if (this.rafPending || typeof requestAnimationFrame === 'undefined') {
      return;
    }
    this.rafPending = true;
    requestAnimationFrame(() => {
      this.rafPending = false;
      this.attachAll();
    });
  }

  private attachAll(): void {
    this.attachDrawers();
    this.attachModals();
    this.attachSiders();
    this.attachSplitPanes();
    this.attachTables();
  }

  private attachDrawers(): void {
    const wrappers = this.doc.querySelectorAll<HTMLElement>('.ant-drawer-content-wrapper');
    wrappers.forEach((wrapper) => {
      if (wrapper.dataset['upmResizable'] === '1') {
        return;
      }
      const drawer = wrapper.closest<HTMLElement>('.ant-drawer');
      if (
        drawer?.classList.contains('ant-drawer-top') ||
        drawer?.classList.contains('ant-drawer-bottom')
      ) {
        return;
      }
      wrapper.dataset['upmResizable'] = '1';
      const isLeft = drawer?.classList.contains('ant-drawer-left') ?? false;
      const defaultWidth = wrapper.style.width || '';

      const handle = this.createHandle(
        isLeft ? 'upm-resize-edge upm-resize-edge--right' : 'upm-resize-edge upm-resize-edge--left',
        'Kéo để tăng/giảm độ rộng ngăn kéo (nhấn đúp để đặt lại)',
      );
      wrapper.appendChild(handle);

      handle.addEventListener('dblclick', (ev) => {
        ev.stopPropagation();
        wrapper.style.width = defaultWidth;
      });

      this.bindDrag(
        handle,
        (dx) => {
          const base = wrapper.getBoundingClientRect().width;
          const delta = isLeft ? dx : -dx;
          return {
            move: (moveDx) => {
              const w = this.clamp(
                base + (isLeft ? moveDx : -moveDx),
                320,
                Math.max(420, window.innerWidth - 24),
              );
              wrapper.style.transition = 'none';
              wrapper.style.width = `${Math.round(w)}px`;
            },
            end: () => {
              wrapper.style.transition = '';
              void delta;
            },
          };
        },
        'ew-resize',
      );
    });
  }

  private attachModals(): void {
    const modals = this.doc.querySelectorAll<HTMLElement>('.ant-modal');
    modals.forEach((modal) => {
      const content = modal.querySelector<HTMLElement>('.ant-modal-content');
      if (!content || modal.dataset['upmResizable'] === '1') {
        return;
      }
      modal.dataset['upmResizable'] = '1';
      const defaultWidth = modal.style.width || '';
      const body = content.querySelector<HTMLElement>('.ant-modal-body');
      const defaultBodyHeight = body?.style.height || '';

      const rightHandle = this.createHandle(
        'upm-resize-edge upm-resize-edge--right',
        'Kéo để tăng/giảm độ rộng hộp thoại (nhấn đúp để đặt lại)',
      );
      const bottomHandle = this.createHandle(
        'upm-resize-edge upm-resize-edge--bottom',
        'Kéo để tăng/giảm chiều cao hộp thoại (nhấn đúp để đặt lại)',
      );
      const cornerHandle = this.createHandle(
        'upm-resize-corner',
        'Kéo góc để thay đổi kích thước hộp thoại (nhấn đúp để đặt lại)',
      );

      content.appendChild(rightHandle);
      content.appendChild(bottomHandle);
      content.appendChild(cornerHandle);

      const resetAll = (ev: MouseEvent) => {
        ev.stopPropagation();
        modal.style.width = defaultWidth;
        modal.style.maxWidth = '';
        if (body) {
          body.style.height = defaultBodyHeight;
          body.style.maxHeight = '';
          body.style.overflowY = '';
        }
      };

      rightHandle.addEventListener('dblclick', resetAll);
      bottomHandle.addEventListener('dblclick', resetAll);
      cornerHandle.addEventListener('dblclick', resetAll);

      this.bindDrag(
        rightHandle,
        () => {
          const startW = modal.getBoundingClientRect().width;
          return {
            move: (dx) => {
              const w = this.clamp(startW + dx * 1.4, 340, Math.max(400, window.innerWidth - 32));
              modal.style.maxWidth = '96vw';
              modal.style.width = `${Math.round(w)}px`;
            },
          };
        },
        'ew-resize',
      );

      this.bindDrag(
        bottomHandle,
        () => {
          const startH = body
            ? body.getBoundingClientRect().height
            : content.getBoundingClientRect().height;
          return {
            move: (_dx, dy) => {
              if (!body) {
                return;
              }
              const h = this.clamp(startH + dy, 120, Math.max(240, window.innerHeight - 160));
              body.style.height = `${Math.round(h)}px`;
              body.style.maxHeight = '80vh';
              body.style.overflowY = 'auto';
            },
          };
        },
        'ns-resize',
      );

      this.bindDrag(
        cornerHandle,
        () => {
          const startW = modal.getBoundingClientRect().width;
          const startH = body
            ? body.getBoundingClientRect().height
            : content.getBoundingClientRect().height;
          return {
            move: (dx, dy) => {
              const w = this.clamp(startW + dx * 1.4, 340, Math.max(400, window.innerWidth - 32));
              modal.style.maxWidth = '96vw';
              modal.style.width = `${Math.round(w)}px`;
              if (body) {
                const h = this.clamp(startH + dy, 120, Math.max(240, window.innerHeight - 160));
                body.style.height = `${Math.round(h)}px`;
                body.style.maxHeight = '80vh';
                body.style.overflowY = 'auto';
              }
            },
          };
        },
        'nwse-resize',
      );
    });
  }

  private attachSiders(): void {
    const siders = this.doc.querySelectorAll<HTMLElement>('.ant-layout-sider');
    siders.forEach((sider) => {
      if (sider.dataset['upmResizable'] === '1') {
        return;
      }
      sider.dataset['upmResizable'] = '1';
      const handle = this.createHandle(
        'upm-resize-edge upm-resize-edge--right upm-resize-edge--sider',
        'Kéo để thay đổi độ rộng thanh điều hướng (nhấn đúp để đặt lại)',
      );
      sider.appendChild(handle);

      handle.addEventListener('dblclick', (ev) => {
        ev.stopPropagation();
        sider.style.width = '';
        sider.style.minWidth = '';
        sider.style.maxWidth = '';
        sider.style.flex = '';
      });

      this.bindDrag(
        handle,
        () => {
          const startW = sider.getBoundingClientRect().width;
          return {
            move: (dx) => {
              if (sider.classList.contains('ant-layout-sider-collapsed')) {
                return;
              }
              const w = this.clamp(startW + dx, 180, 420);
              const px = `${Math.round(w)}px`;
              sider.style.transition = 'none';
              sider.style.width = px;
              sider.style.minWidth = px;
              sider.style.maxWidth = px;
              sider.style.flex = `0 0 ${px}`;
            },
            end: () => {
              sider.style.transition = '';
            },
          };
        },
        'ew-resize',
      );
    });
  }

  private attachSplitPanes(): void {
    const panes = this.doc.querySelectorAll<HTMLElement>('aside.cho, [data-resizable-pane]');
    panes.forEach((pane) => {
      if (pane.dataset['upmResizable'] === '1') {
        return;
      }
      pane.dataset['upmResizable'] = '1';
      const handle = this.createHandle(
        'upm-resize-edge upm-resize-edge--right',
        'Kéo để tăng/giảm độ rộng danh sách bên trái (nhấn đúp để đặt lại)',
      );
      pane.appendChild(handle);

      const gridParent = pane.parentElement;
      const resetPane = (ev: MouseEvent) => {
        ev.stopPropagation();
        pane.style.width = '';
        pane.style.minWidth = '';
        if (gridParent) {
          gridParent.style.gridTemplateColumns = '';
        }
      };
      handle.addEventListener('dblclick', resetPane);

      this.bindDrag(
        handle,
        () => {
          const startW = pane.getBoundingClientRect().width;
          const usesGrid = gridParent && getComputedStyle(gridParent).display === 'grid';
          return {
            move: (dx) => {
              const w = this.clamp(startW + dx, 200, Math.min(640, window.innerWidth * 0.6));
              const px = `${Math.round(w)}px`;
              if (usesGrid && gridParent) {
                gridParent.style.gridTemplateColumns = `${px} minmax(0, 1fr)`;
              } else {
                pane.style.width = px;
                pane.style.minWidth = px;
              }
            },
          };
        },
        'ew-resize',
      );
    });
  }

  private attachTables(): void {
    const headers = this.doc.querySelectorAll<HTMLTableCellElement>('table thead th');
    headers.forEach((th) => {
      if (
        th.dataset['upmColResizable'] === '1' ||
        th.classList.contains('ant-table-selection-column') ||
        th.classList.contains('upm-no-resize')
      ) {
        return;
      }
      th.dataset['upmColResizable'] = '1';
      th.classList.add('upm-resizable-th');

      const handle = this.doc.createElement('span');
      handle.className = 'upm-col-resizer';
      handle.setAttribute('aria-hidden', 'true');
      handle.title = 'Kéo để thay đổi độ rộng cột (nhấn đúp để đặt lại)';
      th.appendChild(handle);

      handle.addEventListener('click', (ev) => ev.stopPropagation());
      handle.addEventListener('dblclick', (ev) => {
        ev.stopPropagation();
        const table = th.closest('table');
        if (!table) {
          return;
        }
        table.style.tableLayout = '';
        table.querySelectorAll<HTMLElement>('thead th').forEach((cell) => {
          cell.style.width = '';
        });
      });

      this.bindDrag(
        handle,
        () => {
          const table = th.closest('table');
          const allHeaders = table
            ? Array.from(table.querySelectorAll<HTMLElement>('thead tr:first-child th'))
            : [th];
          if (table && table.style.tableLayout !== 'fixed') {
            allHeaders.forEach((cell) => {
              const w = cell.getBoundingClientRect().width;
              if (w > 0) {
                cell.style.width = `${Math.round(w)}px`;
              }
            });
            table.style.tableLayout = 'fixed';
          }
          const startW = th.getBoundingClientRect().width;
          return {
            move: (dx) => {
              const w = this.clamp(startW + dx, 56, 900);
              th.style.width = `${Math.round(w)}px`;
            },
          };
        },
        'col-resize',
      );
    });
  }

  private createHandle(className: string, title: string): HTMLDivElement {
    const el = this.doc.createElement('div');
    el.className = className;
    el.setAttribute('aria-hidden', 'true');
    el.title = title;
    return el;
  }

  private bindDrag(
    handle: HTMLElement,
    onStart: (
      dx: number,
      dy: number,
    ) => {
      move: (dx: number, dy: number) => void;
      end?: () => void;
    },
    cursor: string,
  ): void {
    handle.addEventListener('pointerdown', (ev) => {
      if (ev.button !== 0) {
        return;
      }
      ev.preventDefault();
      ev.stopPropagation();
      const startX = ev.clientX;
      const startY = ev.clientY;
      const session = onStart(0, 0);

      handle.classList.add('upm-resize-active');
      this.doc.body.classList.add('upm-resizing');
      this.doc.body.style.cursor = cursor;

      const onMove = (moveEv: PointerEvent) => {
        session.move(moveEv.clientX - startX, moveEv.clientY - startY);
      };

      const onUp = () => {
        window.removeEventListener('pointermove', onMove);
        window.removeEventListener('pointerup', onUp);
        window.removeEventListener('pointercancel', onUp);
        handle.classList.remove('upm-resize-active');
        this.doc.body.classList.remove('upm-resizing');
        this.doc.body.style.cursor = '';
        session.end?.();
      };

      window.addEventListener('pointermove', onMove);
      window.addEventListener('pointerup', onUp);
      window.addEventListener('pointercancel', onUp);
    });
  }

  private clamp(val: number, min: number, max: number): number {
    return Math.min(max, Math.max(min, val));
  }
}
