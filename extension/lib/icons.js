/* QR Okuyucu — ortak çizgi ikonlar ve tür renkleri (masaüstü uygulamalarıyla aynı set).
 * Popup'ta <script>, sayfada toast.js'ten önce enjekte edilir. Sabit, güvenilir içerik. */
(function (g) {
  'use strict';
  const P = {
    scan: 'M3,8 V5 A2,2 0 0 1 5,3 H8 M16,3 H19 A2,2 0 0 1 21,5 V8 M21,16 V19 A2,2 0 0 1 19,21 H16 M8,21 H5 A2,2 0 0 1 3,19 V16 M7,12 H17',
    monitor: 'M4,4 H20 A1.5,1.5 0 0 1 21.5,5.5 V15 A1.5,1.5 0 0 1 20,16.5 H4 A1.5,1.5 0 0 1 2.5,15 V5.5 A1.5,1.5 0 0 1 4,4 Z M8,20.5 H16 M12,16.5 V20.5',
    image: 'M5,3 H19 A2,2 0 0 1 21,5 V19 A2,2 0 0 1 19,21 H5 A2,2 0 0 1 3,19 V5 A2,2 0 0 1 5,3 Z M21,15 L16,10 L5,21 M9,7 A2,2 0 1 0 9,11 A2,2 0 1 0 9,7 Z',
    url: 'M10,13 A5,5 0 0 0 17.5,13.5 L20.5,10.5 A5,5 0 0 0 13.5,3.5 L11.8,5.2 M14,11 A5,5 0 0 0 6.5,10.5 L3.5,13.5 A5,5 0 0 0 10.5,20.5 L12.2,18.8',
    wifi: 'M5,12.5 A10,10 0 0 1 19,12.5 M1.5,9 A15,15 0 0 1 22.5,9 M8.5,16 A5,5 0 0 1 15.5,16 M12,20 L12.01,20',
    email: 'M4,4 H20 A2,2 0 0 1 22,6 V18 A2,2 0 0 1 20,20 H4 A2,2 0 0 1 2,18 V6 A2,2 0 0 1 4,4 Z M22,6 L12,13 L2,6',
    phone: 'M8,2 H16 A2,2 0 0 1 18,4 V20 A2,2 0 0 1 16,22 H8 A2,2 0 0 1 6,20 V4 A2,2 0 0 1 8,2 Z M11,18 H13',
    sms: 'M21,15 A2,2 0 0 1 19,17 H7 L3,21 V5 A2,2 0 0 1 5,3 H19 A2,2 0 0 1 21,5 Z M8,9 H16 M8,13 H13',
    contact: 'M20,21 V19 A4,4 0 0 0 16,15 H8 A4,4 0 0 0 4,19 V21 M12,3 A4,4 0 1 0 12,11 A4,4 0 1 0 12,3 Z',
    geo: 'M12,22 C12,22 20,15.5 20,10 A8,8 0 0 0 4,10 C4,15.5 12,22 12,22 Z M12,7 A3,3 0 1 0 12,13 A3,3 0 1 0 12,7 Z',
    otp: 'M12,22 C12,22 20,18 20,12 V5 L12,2 L4,5 V12 C4,18 12,22 12,22 Z M9,12 L11,14 L15,10',
    text: 'M4,7 V4 H20 V7 M9,20 H15 M12,4 V20',
    copy: 'M10,9 H19 A2,2 0 0 1 21,11 V19 A2,2 0 0 1 19,21 H10 A2,2 0 0 1 8,19 V11 A2,2 0 0 1 10,9 Z M5,15 H4.5 A1.5,1.5 0 0 1 3,13.5 V4.5 A1.5,1.5 0 0 1 4.5,3 H13.5 A1.5,1.5 0 0 1 15,4.5 V5',
    open: 'M15,3 H21 V9 M10,14 L21,3 M18,13 V19 A2,2 0 0 1 16,21 H5 A2,2 0 0 1 3,19 V8 A2,2 0 0 1 5,6 H11',
    lock: 'M5,11 H19 A2,2 0 0 1 21,13 V20 A2,2 0 0 1 19,22 H5 A2,2 0 0 1 3,20 V13 A2,2 0 0 1 5,11 Z M7,11 V7 A5,5 0 0 1 17,7 V11',
    trash: 'M3,6 H21 M8,6 V4 A2,2 0 0 1 10,2 H14 A2,2 0 0 1 16,4 V6 M19,6 L18,20 A2,2 0 0 1 16,22 H8 A2,2 0 0 1 6,20 L5,6',
    check: 'M20,6 L9,17 L4,12',
    alert: 'M12,2 A10,10 0 1 0 12,22 A10,10 0 1 0 12,2 Z M12,8 V12 M12,16 L12.01,16',
    close: 'M6,6 L18,18 M18,6 L6,18',
    history: 'M3,12 A9,9 0 1 0 6,5.3 L3,8 M3,3 V8 H8 M12,7 V12 L15,14',
    upload: 'M21,15 V19 A2,2 0 0 1 19,21 H5 A2,2 0 0 1 3,19 V15 M17,8 L12,3 L7,8 M12,3 V15',
    keyboard: 'M4,6 H20 A2,2 0 0 1 22,8 V16 A2,2 0 0 1 20,18 H4 A2,2 0 0 1 2,16 V8 A2,2 0 0 1 4,6 Z M6,10 H6.01 M10,10 H10.01 M14,10 H14.01 M18,10 H18.01 M7,14 H17',
  };

  const ACCENT = {
    url: '#38BDF8', wifi: '#A78BFA', email: '#F472B6', phone: '#34D399', sms: '#4ADE80',
    contact: '#FBBF24', geo: '#FB7185', otp: '#F59E0B', text: '#94A3B8',
  };

  const NS = 'http://www.w3.org/2000/svg';

  /** <svg> öğesi üretir (DOM API ile; innerHTML yok). */
  function svg(name, size = 18, stroke = 'currentColor', width = 1.8) {
    const s = document.createElementNS(NS, 'svg');
    s.setAttribute('viewBox', '0 0 24 24');
    s.setAttribute('width', size); s.setAttribute('height', size);
    s.setAttribute('fill', 'none'); s.setAttribute('stroke', stroke);
    s.setAttribute('stroke-width', width);
    s.setAttribute('stroke-linecap', 'round'); s.setAttribute('stroke-linejoin', 'round');
    s.setAttribute('aria-hidden', 'true');
    const p = document.createElementNS(NS, 'path');
    p.setAttribute('d', P[name] || P.text);
    s.appendChild(p);
    return s;
  }

  const accent = (type) => ACCENT[type] || ACCENT.text;
  const iconFor = (type) => (P[type] && ACCENT[type] ? type : 'text');

  g.QRIcons = { svg, accent, iconFor };
})(typeof self !== 'undefined' ? self : globalThis);
