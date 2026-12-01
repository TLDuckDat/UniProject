import { DOCUMENT } from '@angular/common';
import { TestBed } from '@angular/core/testing';
import { describe, expect, it } from 'vitest';

import { ResizeManagerService } from './resize-manager.service';

describe('ResizeManagerService', () => {
  it('tạo được service mà không lỗi và gắn tay cầm cho bảng', () => {
    const doc = TestBed.inject(DOCUMENT);
    const table = doc.createElement('table');
    const thead = doc.createElement('thead');
    const tr = doc.createElement('tr');
    const th = doc.createElement('th');
    th.textContent = 'Sinh viên';
    tr.appendChild(th);
    thead.appendChild(tr);
    table.appendChild(thead);
    doc.body.appendChild(table);

    const svc = TestBed.inject(ResizeManagerService) as unknown as { attachAll(): void };
    expect(svc).toBeTruthy();
    svc.attachAll();

    const resizer = th.querySelector('.upm-col-resizer');
    expect(resizer).toBeTruthy();
    expect(th.classList.contains('upm-resizable-th')).toBe(true);

    table.remove();
  });

  it('gắn tay cầm kéo cho ngăn kéo và hộp thoại', () => {
    const doc = TestBed.inject(DOCUMENT);
    const drawer = doc.createElement('div');
    drawer.className = 'ant-drawer ant-drawer-right';
    const wrapper = doc.createElement('div');
    wrapper.className = 'ant-drawer-content-wrapper';
    drawer.appendChild(wrapper);
    doc.body.appendChild(drawer);

    const modal = doc.createElement('div');
    modal.className = 'ant-modal';
    const content = doc.createElement('div');
    content.className = 'ant-modal-content';
    modal.appendChild(content);
    doc.body.appendChild(modal);

    const svc = TestBed.inject(ResizeManagerService) as unknown as { attachAll(): void };
    svc.attachAll();

    expect(wrapper.querySelector('.upm-resize-edge--left')).toBeTruthy();
    expect(content.querySelector('.upm-resize-corner')).toBeTruthy();

    drawer.remove();
    modal.remove();
  });
});
