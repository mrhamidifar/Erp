"""Real Chromium acceptance checks. Run against an isolated rebuilt web host."""
import argparse
import json
from pathlib import Path
from playwright.sync_api import sync_playwright

parser = argparse.ArgumentParser()
parser.add_argument('--url', default='http://127.0.0.1:5089')
parser.add_argument('--output', required=True)
args = parser.parse_args()
out = Path(args.output)
out.mkdir(parents=True, exist_ok=True)
checks = []
geometry = []
with sync_playwright() as p:
    browser = p.chromium.launch(executable_path='/usr/bin/google-chrome', headless=True, args=['--no-sandbox'])
    page = browser.new_page(viewport={'width': 1440, 'height': 900})
    errors = []
    page.on('pageerror', lambda e: errors.append(str(e)))
    page.goto(args.url + '/w/sample-form')
    window = page.locator('[data-code="sample-form"]')
    window.wait_for()
    page.wait_for_timeout(1000)
    assert page.locator('.desktop-brand').count() == 0
    checks.append('welcome hidden when window open')
    for selector in ['input', 'textarea']:
        window.locator(selector).first.focus()
        page.keyboard.press('Escape')
        page.wait_for_timeout(200)
        assert window.count() == 1, f'{selector} Escape closed window'
        checks.append(selector + ' Escape safe')
    for html in ['<select><option>test</option></select>', '<div contenteditable="true"><span>editor</span></div>']:
        window.evaluate('(e,html)=>e.querySelector(".window-content").insertAdjacentHTML("beforeend",html)', html)
        target = window.locator('select' if '<select' in html else '[contenteditable]')
        target.focus()
        page.keyboard.press('Escape')
        page.wait_for_timeout(200)
        assert window.count() == 1
        checks.append('select Escape safe' if '<select' in html else 'contenteditable Escape safe')
        target.evaluate('(e)=>e.remove()')
    title = window.locator('.window-titlebar')
    title.evaluate('(e)=>e.setAttribute("tabindex","0")')
    page.locator('.mud-input-adornment button').first.click()
    page.locator('.mud-popover-open').wait_for(state='visible')
    title.focus()
    page.keyboard.press('Escape')
    page.wait_for_timeout(300)
    assert window.count() == 1, 'open Mud popover Escape closed window'
    checks.append('open Mud popover Escape safe from titlebar')
    page.reload()
    window.wait_for()
    page.wait_for_timeout(500)
    title.evaluate('(e)=>e.setAttribute("tabindex","0")')
    page.evaluate('''() => {
        const overlay = document.createElement('div');
        overlay.className = 'mud-overlay';
        overlay.id = 'regression-overlay';
        overlay.style.cssText = 'position:fixed;inset:0;display:block';
        document.body.append(overlay);
        window.ignoredEscapePrevented = null;
        window.recordEscape = e => { if(e.key === 'Escape') window.ignoredEscapePrevented = e.defaultPrevented; };
        document.addEventListener('keydown', window.recordEscape);
    }''')
    title.focus()
    page.keyboard.press('Escape')
    page.wait_for_timeout(200)
    assert window.count() == 1, 'visible Mud overlay Escape closed window'
    assert page.evaluate('window.ignoredEscapePrevented') is False
    page.evaluate('''() => {
        document.querySelector('#regression-overlay').remove();
        document.removeEventListener('keydown', window.recordEscape);
    }''')
    checks.append('visible Mud overlay Escape ignored without preventDefault')
    window.locator('input').first.focus()
    page.keyboard.press('Control+k')
    page.locator('.erp-palette').wait_for()
    page.locator('.erp-palette input').focus()
    page.keyboard.press('Escape')
    page.wait_for_timeout(200)
    assert page.locator('.erp-palette').count() == 0 and window.count() == 1
    checks.append('palette dismiss never closes underlying window')
    buttons = window.locator('.window-actions button')
    assert buttons.evaluate_all('(es)=>es.map(e=>e.getAttribute("aria-label"))') == ['کوچک کردن', 'بزرگ کردن', 'بستن']
    rects = buttons.evaluate_all('(es)=>es.map(e=>e.getBoundingClientRect().x)')
    assert rects[0] > rects[1] > rects[2], rects
    group_box = window.locator('.window-actions').bounding_box()
    title_box = title.bounding_box()
    assert group_box is not None and title_box is not None
    gap = group_box['x'] - title_box['x']
    assert 0 <= gap <= 16, gap
    checks.append('DOM min/max/close; RTL physical order; controls at physical left')
    page.screenshot(path=str(out / 'erp036-038-desktop.png'), full_page=True)
    title.focus()
    page.keyboard.press('Escape')
    page.wait_for_timeout(300)
    assert window.count() == 0, 'titlebar Escape did not close'
    checks.append('titlebar Escape closes')
    # Geometry of the actual SVGs matters: RTL DOM order alone is not proof.
    for theme in ['light', 'dark']:
        page.goto(args.url + '/w/about')
        page.locator('.window-actions button').first.wait_for()
        page.wait_for_timeout(500)
        if theme == 'dark':
            page.locator('[aria-label="تغییر پوسته"]').click()
        for mode in ['normal', 'maximized']:
            if mode == 'maximized':
                page.locator('[aria-label="بزرگ کردن"]').click()
                page.wait_for_timeout(200)
            controls = page.locator('.window-actions button')
            labels = controls.evaluate_all('(es)=>es.map(e=>e.ariaLabel)')
            assert labels == ['کوچک کردن', 'بازگردانی' if mode == 'maximized' else 'بزرگ کردن', 'بستن']
            for target in [controls, controls.locator('svg')]:
                xs = target.evaluate_all('(es)=>es.map(e=>e.getBoundingClientRect().x)')
                assert xs[0] > xs[1] > xs[2], (theme, mode, xs)
            paths = controls.evaluate_all('(es)=>es.map(e=>[...e.querySelectorAll("path")].map(p=>p.getAttribute("d")))')
            assert any('M19 6.41' in d for d in paths[2]), paths
            assert 'M19 13H5v-2h14v2z' in paths[0], paths
            group = page.locator('.window-actions').bounding_box()
            title_rect = page.locator('.window-titlebar').bounding_box()
            assert group is not None and title_rect is not None
            assert 0 <= group['x'] - title_rect['x'] <= 16
            close = page.locator('.window-actions button[aria-label="بستن"]')
            minimize = page.locator('.window-actions button[aria-label="کوچک کردن"]')
            close.hover()
            danger = close.evaluate('(e)=>getComputedStyle(e).backgroundColor')
            assert danger == 'rgb(185, 28, 28)', danger
            minimize.hover()
            assert minimize.evaluate('(e)=>getComputedStyle(e).backgroundColor') != danger
            page.mouse.move(1400, 850)
            geometry.append({'theme': theme, 'mode': mode, 'close_x': xs[2], 'max_x': xs[1], 'min_x': xs[0]})
            page.screenshot(path=str(out / f'physical-order-{theme}-{mode}.png'), full_page=True)
            page.locator('.window-titlebar').screenshot(path=str(out / f'physical-order-{theme}-{mode}-crop.png'))
            checks.append(f'{theme} {mode}: SVG min/max/close RTL at physical left')
    assert not errors, errors
    browser.close()
result = {'passed': len(checks), 'checks': checks, 'screenshot': str(out / 'erp036-038-desktop.png'), 'page_errors': errors, 'geometry': geometry}
(out / 'erp036-038-browser.json').write_text(json.dumps(result, ensure_ascii=False, indent=2))
print(json.dumps(result, ensure_ascii=False, indent=2))