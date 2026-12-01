# SVG Sidebar Icon Fix

The Apply script replaces the two navigation blocks in `Views/Shared/_Layout.cshtml` with inline SVGs. The icon markup contains no decorative Unicode glyphs. It covers customer, guest, operations and Admin navigation, including the UC2 routes.

The UC2 stylesheet adds:

```css
.side-nav a .nav-icon {
    width: 16px;
    height: 16px;
    flex: 0 0 16px;
    display: inline-flex;
    align-items: center;
    justify-content: center;
    line-height: 1;
}
.side-nav a .nav-icon svg {
    width: 16px;
    height: 16px;
    display: block;
    stroke: currentColor;
}
```

No external icon font, web request, JavaScript library or font installation is needed.
