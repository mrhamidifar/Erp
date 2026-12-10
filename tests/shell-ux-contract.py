"""Source contracts for shell design tokens; behavioral QA complements these."""
from pathlib import Path
import unittest
ROOT = Path(__file__).resolve().parents[1]
CSS = ROOT / 'src/Erp.UI.Shared/wwwroot/css/erp-desktop.css'
class ShellContracts(unittest.TestCase):
    def test_close_hover_targets_close_not_position(self):
        css = CSS.read_text()
        self.assertNotIn(".window-actions button:first-child:hover", css)
        self.assertIn('.window-actions button[aria-label="بستن"]:hover', css)
    def test_content_cap_can_be_opted_out_by_content(self):
        css = CSS.read_text()
        self.assertIn('.window-content-inner{max-width:1200px', css)
        self.assertIn('.window-content:has(.erp-content-fluid)', css)
    def test_colors_and_shadows_are_tokens(self):
        import re
        css = CSS.read_text()
        for body in re.findall(r'\{([^{}]*)\}', css):
            for declaration in body.split(';'):
                if not declaration.strip().startswith('--'):
                    self.assertNotRegex(declaration, r'#[0-9a-fA-F]{3,8}\b')
        self.assertIn('.erp-palette{border-radius:12px', css)
        self.assertIn('.window-actions button{border-radius:8px', css)
    def test_search_wrapper_owns_focus_ring(self):
        css = CSS.read_text()
        self.assertIn('.shell-search:focus-within{outline:2px solid var(--erp-brand-turquoise)', css)
        self.assertIn('.shell-search input:focus-visible{outline:none', css)
    def test_launcher_meets_taskbar_with_square_bottom(self):
        css = CSS.read_text()
        self.assertIn('.erp-launcher{bottom:var(--erp-taskbar-height);border-radius:12px 12px 0 0;', css)
    def test_focus_and_selection_use_brand_turquoise(self):
        css = CSS.read_text()
        self.assertIn('button:focus-visible,input:focus-visible{outline:2px solid var(--erp-brand-turquoise)', css)
        self.assertIn('.erp-palette button.selected{background:var(--erp-input);outline:2px solid var(--erp-brand-turquoise)', css)
    def test_inactive_titlebar_uses_workspace_background(self):
        self.assertIn('.window-titlebar{background:var(--erp-bg);', CSS.read_text())
    def test_focus_surfaces(self):
        css = CSS.read_text()
        self.assertIn('--erp-title-active:', css)
        self.assertIn('--erp-input:', css)
        self.assertIn('background:var(--erp-title-active)', css)
        self.assertIn('background:var(--erp-input)', css)
if __name__ == '__main__': unittest.main()
