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
with sync_playwright() as p:
    browser = p.chromium.launch(executable_path='/usr/bin/google-chrome', headless=True, args=['--no-sandbox'])
    page = browser.new_page(viewport={'width': 1440, 'height': 900})
    errors = []
    page.on('pageerror', lambda e: errors.append(str(e)))
    page.goto(args.url + '/w/sample-form')
    window = page.locator('[data-code="sample-form"]')
    window.wait_for()
    page.wait_for_timeout(1000)
    assert page.locator('.desktop-brand').evaluate('(e)=>e.complete && e.naturalWidth>0')
    checks.append('local logo loaded')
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
    page.locator('.mud-popover-open').evaluate_all('(es)=>es.forEach(e=>e.classList.remove("mud-popover-open"))')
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
    page.locator('.mud-popover-open').evaluate_all('(es)=>es.forEach(e=>e.classList.remove("mud-popover-open"))')
    window.locator('input').first.focus()
    page.keyboard.press('Control+k')
    page.locator('.erp-palette').wait_for()
    page.locator('.erp-palette input').focus()
    page.keyboard.press('Escape')
    page.wait_for_timeout(200)
    assert page.locator('.erp-palette').count() == 0 and window.count() == 1
    checks.append('palette dismiss never closes underlying window')
    buttons = window.locator('.window-actions button')
    assert buttons.all_text_contents() == ['×', '□', '−'], buttons.all_text_contents()
    rects = buttons.evaluate_all('(es)=>es.map(e=>e.getBoundingClientRect().x)')
    assert rects[0] > rects[1] > rects[2], rects
    group_box = window.locator('.window-actions').bounding_box()
    title_box = title.bounding_box()
    assert group_box is not None and title_box is not None
    gap = group_box['x'] - title_box['x']
    assert 0 <= gap <= 16, gap
    checks.append('DOM close/max/min; RTL physical order; controls at physical left')
    page.screenshot(path=str(out / 'erp036-038-desktop.png'), full_page=True)
    title.focus()
    page.keyboard.press('Escape')
    page.wait_for_timeout(300)
    assert window.count() == 0, 'titlebar Escape did not close'
    checks.append('titlebar Escape closes')
    assert not errors, errors
    browser.close()
result = {'passed': len(checks), 'checks': checks, 'screenshot': str(out / 'erp036-038-desktop.png'), 'page_errors': errors}
(out / 'erp036-038-browser.json').write_text(json.dumps(result, ensure_ascii=False, indent=2))
print(json.dumps(result, ensure_ascii=False, indent=2))
