import { readFile } from 'node:fs/promises';
import assert from 'node:assert/strict';

// gridNav must walk rows across thead + tbody (per-section children used to trap arrows in the header).
function makeCell(label, tag = 'TD') {
    const cell = {
        tagName: tag, label, children: [], parentElement: null, tabIndex: -1,
        getBoundingClientRect: () => ({ width: 100 }),
        get nextElementSibling() { const sib = cell.parentElement?.children ?? []; return sib[sib.indexOf(cell) + 1] ?? null; },
        get previousElementSibling() { const sib = cell.parentElement?.children ?? []; return sib[sib.indexOf(cell) - 1] ?? null; },
        focus() { globalThis.document.activeElement = cell; },
        closest(selector) {
            if (selector === 'td, th') return cell;
            if (selector === 'table') return cell.parentElement?.parentElement?.parentElement ?? null;
            return null;
        },
    };
    return cell;
}
function makeRow(cells) {
    const row = { children: cells, parentElement: null };
    for (const c of cells) c.parentElement = row;
    return row;
}
const headerRow = makeRow([makeCell('h0', 'TH'), makeCell('h1', 'TH'), makeCell('h2', 'TH')]);
const row1 = makeRow([makeCell('r1c0'), makeCell('r1c1'), makeCell('r1c2')]);
const row2 = makeRow([makeCell('r2c0'), makeCell('r2c1'), makeCell('r2c2')]);
const thead = { children: [headerRow], parentElement: null };
const tbody = { children: [row1, row2], parentElement: null };
headerRow.parentElement = thead; row1.parentElement = tbody; row2.parentElement = tbody;
const gridEl = {
    contains: el => [headerRow, row1, row2].includes(el.parentElement),
    querySelectorAll: () => [headerRow.children, row1.children, row2.children].flat(),
};
const table = { querySelectorAll: selector => selector.includes('thead') ? [...thead.children, ...tbody.children] : [] };
thead.parentElement = tbody.parentElement = table;

globalThis.document = { activeElement: null };
globalThis.window = {};
const source = await readFile(new URL('../src/Erp.UI.Shared/wwwroot/js/erp-desktop.js', import.meta.url), 'utf8');
const stubbed = source.replace(/^import .*erp-idle\.js.*$/m, 'const startIdle = () => () => {};');
const { gridNav } = await import('data:text/javascript;base64,' + Buffer.from(stubbed).toString('base64'));

assert.equal(gridNav(gridEl, 'ArrowDown'), true);
assert.equal(document.activeElement.label, 'h0');
assert.equal(gridNav(gridEl, 'ArrowDown'), true);
assert.equal(document.activeElement.label, 'r1c0', 'ArrowDown from header must reach first data row');
assert.equal(gridNav(gridEl, 'ArrowDown'), true);
assert.equal(document.activeElement.label, 'r2c0');
assert.equal(gridNav(gridEl, 'ArrowUp'), true);
assert.equal(document.activeElement.label, 'r1c0');
assert.equal(gridNav(gridEl, 'ArrowRight'), true);
assert.equal(document.activeElement.label, 'r1c1');
assert.equal(gridNav(gridEl, 'ArrowLeft'), true);
assert.equal(document.activeElement.label, 'r1c0');
assert.equal(gridNav(gridEl, 'ArrowUp'), true);
assert.equal(document.activeElement.label, 'h0', 'ArrowUp from first data row returns to header');
console.log('PASS gridNav crosses thead/tbody rows and moves left/right/up/down');
