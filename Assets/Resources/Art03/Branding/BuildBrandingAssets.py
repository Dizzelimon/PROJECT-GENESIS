#!/usr/bin/env python3
"""
PROJECT GENESIS 0.3.0 — Original Branding, Sunrise Emblem & Accent Cyrillic/Latin Font Builder.

100% procedural geometric vector + wedge-serif glyph generator (zero third-party fonts or assets).
Rebuilds:
  - Assets/Resources/Art03/Branding/SunriseEmblem.svg
  - Assets/Resources/Art03/Branding/GlyphTable.txt
  - Assets/Resources/Art03/Branding/Kerning.txt
  - Assets/Resources/Art03/Branding/AccentFontSpec.json
Optionally exports high-resolution reference sheets (outside Assets/) with --export-refs <dir>.

Usage:
  python Assets/Resources/Art03/Branding/BuildBrandingAssets.py
  python Assets/Resources/Art03/Branding/BuildBrandingAssets.py --export-refs <path>
"""

import argparse
import json
import math
import os
import sys
from pathlib import Path

from PIL import Image, ImageDraw

# ---------------------------------------------------------------------------
# Typography Metrics (design pixel space, rasterized at 4x supersampling)
# ---------------------------------------------------------------------------
CELL_H = 40
SS = 4  # 4x4 supersampling for crisp antialiased wedge serifs and curves

CAP_TOP = 7.0
X_TOP = 14.0
CAP_MID = 18.8
X_MID = 22.0
BASE = 31.0
DESC = 37.2

# Stroke weights (calligraphic display serif: sturdy vertical stems, refined horizontals)
W_CAP_V = 2.65
W_CAP_H = 1.65
W_LOW_V = 2.30
W_LOW_H = 1.50
W_DIAG_THICK = 2.50
W_DIAG_THIN = 1.65

HEX_LUT = "0123456789ABCDEF"


class GlyphCanvas:
    """4x supersampled pure-vector glyph rasterizer with wedge serif primitives."""

    def __init__(self, width: int, height: int = CELL_H):
        self.width = width
        self.height = height
        self.img = Image.new("L", (width * SS, height * SS), 0)
        self.draw = ImageDraw.Draw(self.img)

    def _p(self, x: float, y: float):
        return (x * SS, y * SS)

    def poly(self, pts, fill=255):
        self.draw.polygon([self._p(x, y) for x, y in pts], fill=fill)

    def circle(self, cx: float, cy: float, r: float, fill=255):
        self.draw.ellipse(
            [(cx - r) * SS, (cy - r) * SS, (cx + r) * SS, (cy + r) * SS],
            fill=fill,
        )

    def rect(self, x0: float, y0: float, x1: float, y1: float, fill=255):
        if x1 < x0:
            x0, x1 = x1, x0
        if y1 < y0:
            y0, y1 = y1, y0
        self.draw.rectangle([x0 * SS, y0 * SS, x1 * SS, y1 * SS], fill=fill)

    def wedge_serif(
        self,
        cx: float,
        y: float,
        half_stem: float,
        direction: str,
        side: str = "both",
        spread: float = 2.0,
        bracket: float = 1.9,
        foot: float = 0.85,
    ):
        """
        Draws a subtle flared wedge serif at the top or bottom of a vertical stem.
        direction: 'top' (flat top edge at y, flares down into stem)
                   'bot' (flat bottom edge at y, flares up into stem)
        """
        dy = 1.0 if direction == "top" else -1.0
        xl = cx - half_stem - (spread if side in ("both", "left") else 0.0)
        xr = cx + half_stem + (spread if side in ("both", "right") else 0.0)
        pts = [
            (xl, y),
            (xr, y),
            (xr, y + dy * foot),
            (cx + half_stem, y + dy * bracket),
            (cx - half_stem, y + dy * bracket),
            (xl, y + dy * foot),
        ]
        self.poly(pts)

    def stem(
        self,
        cx: float,
        y0: float,
        y1: float,
        w: float = W_CAP_V,
        top_serif: str = "both",
        bot_serif: str = "both",
        serif_scale: float = 1.0,
    ):
        hw = w * 0.5
        self.rect(cx - hw, y0, cx + hw, y1)
        sp = 1.95 * serif_scale
        br = 2.05 * serif_scale
        ft = 0.78 * serif_scale
        if top_serif != "none":
            self.wedge_serif(cx, y0, hw, "top", top_serif, sp, br, ft)
        if bot_serif != "none":
            self.wedge_serif(cx, y1, hw, "bot", bot_serif, sp, br, ft)

    def bar(
        self,
        x0: float,
        x1: float,
        cy: float,
        t: float = W_CAP_H,
        left_beak: float = 0.0,
        right_beak: float = 0.0,
    ):
        """
        Horizontal bar with optional flared wedge beaks at ends.
        Positive beak flares downward, negative beak flares upward.
        """
        ht = t * 0.5
        self.rect(x0, cy - ht, x1, cy + ht)
        if abs(left_beak) > 0.01:
            s = 1.0 if left_beak > 0 else -1.0
            a = abs(left_beak)
            self.poly(
                [
                    (x0, cy - s * ht),
                    (x0 + 1.15, cy - s * ht),
                    (x0 + 2.3, cy + s * ht),
                    (x0 + 0.7, cy + s * (ht + a)),
                    (x0, cy + s * (ht + a)),
                ]
            )
        if abs(right_beak) > 0.01:
            s = 1.0 if right_beak > 0 else -1.0
            a = abs(right_beak)
            self.poly(
                [
                    (x1, cy - s * ht),
                    (x1 - 1.15, cy - s * ht),
                    (x1 - 2.3, cy + s * ht),
                    (x1 - 0.7, cy + s * (ht + a)),
                    (x1, cy + s * (ht + a)),
                ]
            )

    def diag(
        self,
        x0: float,
        y0: float,
        x1: float,
        y1: float,
        w: float = W_DIAG_THICK,
        top_serif: str = "none",
        bot_serif: str = "none",
        serif_scale: float = 0.9,
    ):
        """Diagonal stroke with clean horizontal cut caps at y0 and y1."""
        dx = x1 - x0
        dy = y1 - y0
        length = math.hypot(dx, dy)
        if length < 1e-4:
            return
        # Horizontal half-width so perpendicular thickness equals w
        sin_a = abs(dy) / length
        hx = (w * 0.5) / max(sin_a, 0.38)
        self.poly(
            [
                (x0 - hx, y0),
                (x0 + hx, y0),
                (x1 + hx, y1),
                (x1 - hx, y1),
            ]
        )
        sp = 1.7 * serif_scale
        br = 1.8 * serif_scale
        ft = 0.72 * serif_scale
        if top_serif != "none":
            self.wedge_serif(x0, min(y0, y1), hx * 0.85, "top", top_serif, sp, br, ft)
        if bot_serif != "none":
            self.wedge_serif(x1 if y1 > y0 else x0, max(y0, y1), hx * 0.85, "bot", bot_serif, sp, br, ft)

    def ribbon(self, points, widths):
        """Smooth variable-width polygon ribbon along sampled points."""
        n = len(points)
        if n < 2:
            return
        left_pts = []
        right_pts = []
        for i in range(n):
            x, y = points[i]
            if i == 0:
                tx = points[1][0] - x
                ty = points[1][1] - y
            elif i == n - 1:
                tx = x - points[i - 1][0]
                ty = y - points[i - 1][1]
            else:
                tx = points[i + 1][0] - points[i - 1][0]
                ty = points[i + 1][1] - points[i - 1][1]
            tl = math.hypot(tx, ty)
            if tl < 1e-5:
                nx, ny = 0.0, 1.0
            else:
                nx, ny = -ty / tl, tx / tl
            hw = widths[i] * 0.5
            left_pts.append((x + nx * hw, y + ny * hw))
            right_pts.append((x - nx * hw, y - ny * hw))
        self.poly(left_pts + list(reversed(right_pts)))

    def quad_curve(self, p0, p1, p2, w_v=W_CAP_V, w_h=W_CAP_H, steps=28):
        pts = []
        ws = []
        for i in range(steps + 1):
            t = i / steps
            u = 1.0 - t
            x = u * u * p0[0] + 2 * u * t * p1[0] + t * t * p2[0]
            y = u * u * p0[1] + 2 * u * t * p1[1] + t * t * p2[1]
            dx = 2 * u * (p1[0] - p0[0]) + 2 * t * (p2[0] - p1[0])
            dy = 2 * u * (p1[1] - p0[1]) + 2 * t * (p2[1] - p1[1])
            dl = math.hypot(dx, dy) + 1e-5
            vert_factor = abs(dy) / dl
            w = w_h + (w_v - w_h) * (vert_factor ** 1.15)
            pts.append((x, y))
            ws.append(w)
        self.ribbon(pts, ws)

    def cubic_curve(self, p0, p1, p2, p3, w_v=W_CAP_V, w_h=W_CAP_H, steps=32):
        pts = []
        ws = []
        for i in range(steps + 1):
            t = i / steps
            u = 1.0 - t
            x = (u**3)*p0[0] + 3*(u**2)*t*p1[0] + 3*u*(t**2)*p2[0] + (t**3)*p3[0]
            y = (u**3)*p0[1] + 3*(u**2)*t*p1[1] + 3*u*(t**2)*p2[1] + (t**3)*p3[1]
            dx = 3*(u**2)*(p1[0]-p0[0]) + 6*u*t*(p2[0]-p1[0]) + 3*(t**2)*(p3[0]-p2[0])
            dy = 3*(u**2)*(p1[1]-p0[1]) + 6*u*t*(p2[1]-p1[1]) + 3*(t**2)*(p3[1]-p2[1])
            dl = math.hypot(dx, dy) + 1e-5
            vert_factor = abs(dy) / dl
            w = w_h + (w_v - w_h) * (vert_factor ** 1.15)
            pts.append((x, y))
            ws.append(w)
        self.ribbon(pts, ws)

    def ellipse_arc(
        self,
        cx: float,
        cy: float,
        rx: float,
        ry: float,
        a0_deg: float,
        a1_deg: float,
        w_v: float = W_CAP_V,
        w_h: float = W_CAP_H,
        steps: int = 40,
    ):
        """
        Draws an elliptical arc (angles in degrees, 0=right, 90=down, 180=left, 270=up)
        with calligraphic vertical-thick / horizontal-thin modulation.
        """
        pts = []
        ws = []
        for i in range(steps + 1):
            a = math.radians(a0_deg + (a1_deg - a0_deg) * (i / steps))
            x = cx + rx * math.cos(a)
            y = cy + ry * math.sin(a)
            # Tangent is (-rx sin a, ry cos a); verticality is proportional to |cos a|
            tx = -rx * math.sin(a)
            ty = ry * math.cos(a)
            tl = math.hypot(tx, ty) + 1e-5
            vert_factor = abs(ty) / tl
            w = w_h + (w_v - w_h) * (vert_factor ** 1.2)
            pts.append((x, y))
            ws.append(w)
        self.ribbon(pts, ws)

    def bowl_right(self, x_left: float, x_right: float, y_top: float, y_bot: float, w_v=W_CAP_V, w_h=W_CAP_H):
        """Draws a clean D-shaped right bowl connecting to a left stem at x_left."""
        cy = 0.5 * (y_top + y_bot)
        ry = 0.5 * (y_bot - y_top) - w_h * 0.5
        rx = max(2.0, (x_right - x_left) * 0.62)
        cx = x_right - rx - w_v * 0.45
        self.bar(x_left, cx + 0.5, y_top + w_h * 0.5, w_h)
        self.bar(x_left, cx + 0.5, y_bot - w_h * 0.5, w_h)
        self.ellipse_arc(cx, cy, rx, ry, -90, 90, w_v=w_v, w_h=w_h, steps=30)

    def bowl_left(self, x_left: float, x_right: float, y_top: float, y_bot: float, w_v=W_CAP_V, w_h=W_CAP_H):
        """Draws a clean reversed D-shaped left bowl connecting to a right stem at x_right (for Я)."""
        cy = 0.5 * (y_top + y_bot)
        ry = 0.5 * (y_bot - y_top) - w_h * 0.5
        rx = max(2.0, (x_right - x_left) * 0.62)
        cx = x_left + rx + w_v * 0.45
        self.bar(cx - 0.5, x_right, y_top + w_h * 0.5, w_h)
        self.bar(cx - 0.5, x_right, y_bot - w_h * 0.5, w_h)
        self.ellipse_arc(cx, cy, rx, ry, 90, 270, w_v=w_v, w_h=w_h, steps=30)

    def dieresis(self, cx: float, y_center: float, spread: float = 3.2, r: float = 1.55):
        """Two unmistakable rounded-diamond dots for Ё / ё."""
        self.circle(cx - spread, y_center, r)
        self.circle(cx + spread, y_center, r)

    def breve(self, cx: float, y_bottom: float, rx: float = 4.2, ry: float = 2.6, w: float = 1.55):
        """Unmistakable curved cradle breve arc for Й / й."""
        pts = []
        ws = []
        steps = 24
        for i in range(steps + 1):
            a = math.radians(15 + 150 * (i / steps))  # smile curve: ends up, center down
            x = cx - rx * math.cos(a)
            y = (y_bottom - ry) + ry * math.sin(a)
            taper = 0.72 + 0.35 * math.sin(a)
            pts.append((x, y))
            ws.append(w * taper)
        self.ribbon(pts, ws)
        # Subtle terminal beads so breve is unmistakably distinct from two dots
        self.circle(pts[0][0], pts[0][1], w * 0.44)
        self.circle(pts[-1][0], pts[-1][1], w * 0.44)

    def render_hex_rows(self):
        small = self.img.resize((self.width, self.height), Image.Resampling.BOX)
        px = small.load()
        rows = []
        for y in range(self.height):
            chars = []
            for x in range(self.width):
                v = px[x, y]
                idx = min(15, (v + 8) // 17)
                chars.append(HEX_LUT[idx])
            rows.append("".join(chars))
        return rows


# ---------------------------------------------------------------------------
# Reusable Architectural Shapes (shared geometry ONLY as helpers; every
# Unicode codepoint is registered explicitly — NEVER aliasing Latin->Cyrillic!)
# ---------------------------------------------------------------------------

def draw_cap_A(g: GlyphCanvas, w: int):
    cx = w * 0.5
    g.diag(cx, CAP_TOP, 3.6, BASE, W_DIAG_THIN, "none", "both", 0.92)
    g.diag(cx, CAP_TOP, w - 3.6, BASE, W_DIAG_THICK, "none", "both", 0.95)
    # Crisp pointed apex cap
    g.poly([(cx - 1.2, CAP_TOP + 1.2), (cx, CAP_TOP - 0.3), (cx + 1.2, CAP_TOP + 1.2), (cx, CAP_TOP + 3.0)])
    g.bar(6.2, w - 6.2, 23.0, W_CAP_H)


def draw_cap_B(g: GlyphCanvas, w: int):
    g.stem(4.8, CAP_TOP, BASE, W_CAP_V, "left", "left")
    g.bowl_right(4.8, w - 3.2, CAP_TOP, CAP_MID + 0.6, W_CAP_V * 0.92, W_CAP_H)
    g.bowl_right(4.8, w - 2.2, CAP_MID - 0.8, BASE, W_CAP_V, W_CAP_H)


def draw_cap_C(g: GlyphCanvas, w: int):
    cx = w * 0.5 + 0.8
    cy = 0.5 * (CAP_TOP + BASE)
    rx = w * 0.43 - 1.1
    ry = 0.5 * (BASE - CAP_TOP) - W_CAP_H * 0.5
    g.ellipse_arc(cx, cy, rx, ry, 42, 318, W_CAP_V * 1.05, W_CAP_H, 48)
    # Upper & lower wedge terminal beaks
    a_top = math.radians(318)
    tx, ty = cx + rx * math.cos(a_top), cy + ry * math.sin(a_top)
    g.poly([(tx - 0.5, ty - 1.6), (tx + 1.2, ty - 1.4), (tx + 1.2, ty + 2.6), (tx - 0.8, ty + 0.8)])
    a_bot = math.radians(42)
    bx, by = cx + rx * math.cos(a_bot), cy + ry * math.sin(a_bot)
    g.poly([(bx - 0.6, by - 0.6), (bx + 1.1, by - 2.0), (bx + 1.1, by + 1.4), (bx - 0.5, by + 1.3)])


def draw_cap_E(g: GlyphCanvas, w: int):
    g.stem(4.8, CAP_TOP, BASE, W_CAP_V, "left", "left")
    g.bar(4.8, w - 3.0, CAP_TOP + W_CAP_H * 0.5, W_CAP_H, right_beak=2.3)
    g.bar(4.8, w - 5.2, CAP_MID, W_CAP_H, right_beak=1.3)
    g.bar(4.8, w - 2.6, BASE - W_CAP_H * 0.5, W_CAP_H, right_beak=-2.5)


def draw_cap_H(g: GlyphCanvas, w: int):
    g.stem(4.8, CAP_TOP, BASE, W_CAP_V, "both", "both")
    g.stem(w - 4.8, CAP_TOP, BASE, W_CAP_V, "both", "both")
    g.bar(4.8, w - 4.8, CAP_MID, W_CAP_H)


def draw_cap_K(g: GlyphCanvas, w: int):
    g.stem(4.8, CAP_TOP, BASE, W_CAP_V, "both", "both")
    g.diag(w - 3.8, CAP_TOP, 5.6, CAP_MID + 0.8, W_DIAG_THIN * 1.1, "both", "none", 0.85)
    g.diag(8.4, CAP_MID - 1.8, w - 3.2, BASE, W_DIAG_THICK, "none", "both", 0.92)


def draw_cap_M(g: GlyphCanvas, w: int):
    cx = w * 0.5
    g.stem(4.6, CAP_TOP, BASE, W_CAP_V * 0.92, "left", "both", 0.9)
    g.stem(w - 4.6, CAP_TOP, BASE, W_CAP_V * 0.98, "right", "both", 0.9)
    g.diag(4.8, CAP_TOP, cx, BASE - 2.6, W_DIAG_THICK * 0.95)
    g.diag(w - 4.8, CAP_TOP, cx, BASE - 2.6, W_DIAG_THIN * 1.05)


def draw_cap_O(g: GlyphCanvas, w: int):
    cx = w * 0.5
    cy = 0.5 * (CAP_TOP + BASE)
    rx = w * 0.5 - 3.4
    ry = 0.5 * (BASE - CAP_TOP) - W_CAP_H * 0.5
    g.ellipse_arc(cx, cy, rx, ry, 0, 360, W_CAP_V * 1.05, W_CAP_H, 52)


def draw_cap_P(g: GlyphCanvas, w: int):
    g.stem(4.8, CAP_TOP, BASE, W_CAP_V, "left", "both")
    g.bowl_right(4.8, w - 2.6, CAP_TOP, CAP_MID + 1.8, W_CAP_V * 0.98, W_CAP_H)


def draw_cap_T(g: GlyphCanvas, w: int):
    cx = w * 0.5
    g.stem(cx, CAP_TOP, BASE, W_CAP_V, "none", "both")
    g.bar(2.4, w - 2.4, CAP_TOP + W_CAP_H * 0.5, W_CAP_H, left_beak=2.6, right_beak=2.6)


def draw_cap_X(g: GlyphCanvas, w: int):
    g.diag(4.2, CAP_TOP, w - 4.2, BASE, W_DIAG_THICK, "both", "both", 0.88)
    g.diag(w - 4.2, CAP_TOP, 4.2, BASE, W_DIAG_THIN * 1.08, "both", "both", 0.88)


# ---------------------------------------------------------------------------
# Full Explicit Glyph Builders (Every Cyrillic, Latin, Digit, Punctuation)
# ---------------------------------------------------------------------------

def build_glyph_definitions():
    """
    Returns ordered list of tuples:
      (char, glyph_id, width, advance, draw_fn)
    Every Cyrillic character has its own dedicated glyph_id and explicit entry.
    """
    defs = []

    def reg(ch, gid, width, advance, fn):
        defs.append((ch, gid, width, advance, fn))

    # ==================== CYRILLIC UPPERCASE (А-Я + Ё) ====================
    reg("А", "CYR_A", 20, 20, lambda g: draw_cap_A(g, 20))

    def cyr_be(g: GlyphCanvas):
        g.stem(4.8, CAP_TOP, BASE, W_CAP_V, "left", "left")
        g.bar(4.8, 16.4, CAP_TOP + W_CAP_H * 0.5, W_CAP_H, right_beak=2.6)
        g.bowl_right(4.8, 17.4, CAP_MID - 1.6, BASE, W_CAP_V, W_CAP_H)
    reg("Б", "CYR_BE", 20, 19, cyr_be)

    reg("В", "CYR_VE", 19, 19, lambda g: draw_cap_B(g, 19))

    def cyr_ge(g: GlyphCanvas):
        g.stem(5.0, CAP_TOP, BASE, W_CAP_V, "left", "both")
        g.bar(5.0, 15.8, CAP_TOP + W_CAP_H * 0.5, W_CAP_H, right_beak=3.0)
    reg("Г", "CYR_GE", 18, 17, cyr_ge)

    def cyr_de(g: GlyphCanvas):
        # Classical Cyrillic Д: flared arched left leg, upright right stem,
        # extended baseline bar with two unmistakable wedge descender legs!
        g.bar(6.8, 17.4, CAP_TOP + W_CAP_H * 0.5, W_CAP_H, left_beak=0.0, right_beak=0.0)
        g.stem(16.6, CAP_TOP, BASE - 0.6, W_CAP_V, "right", "none")
        # Graceful sweeping left leg from top-left to baseline
        g.cubic_curve(
            (7.8, CAP_TOP + 0.5),
            (7.5, 19.0),
            (6.5, 27.0),
            (4.5, BASE - 0.8),
            w_v=W_CAP_V * 0.94,
            w_h=W_CAP_H,
        )
        # Extended baseline bridge
        g.bar(2.0, 20.0, BASE - W_CAP_H * 0.55, W_CAP_H * 1.12)
        # Two crisp downward descender legs with wedge tips!
        g.poly([(2.0, BASE - 1.2), (4.4, BASE - 1.2), (3.8, DESC - 0.5), (2.0, DESC - 0.8)])
        g.poly([(17.6, BASE - 1.2), (20.0, BASE - 1.2), (20.0, DESC - 0.8), (18.2, DESC - 0.5)])
    reg("Д", "CYR_DE", 22, 22, cyr_de)

    reg("Е", "CYR_IE", 19, 18, lambda g: draw_cap_E(g, 19))

    def cyr_io(g: GlyphCanvas):
        draw_cap_E(g, 19)
        g.dieresis(10.0, 3.0, spread=3.2, r=1.55)
    reg("Ё", "CYR_IO", 19, 18, cyr_io)

    def cyr_zhe(g: GlyphCanvas):
        # Distinct Cyrillic Ж: bold central stem + 4 flaring symmetric diagonal/curved arms
        cx = 13.0
        g.stem(cx, CAP_TOP, BASE, W_CAP_V, "both", "both", 0.95)
        # Left upper & lower arms meeting waist cleanly
        g.cubic_curve((3.6, CAP_TOP + 0.4), (7.6, CAP_TOP + 4.5), (9.8, CAP_MID - 0.3), (cx - 0.6, CAP_MID), W_DIAG_THICK * 0.95, W_CAP_H)
        g.cubic_curve((cx - 0.6, CAP_MID), (9.6, CAP_MID + 0.6), (7.2, BASE - 4.5), (3.2, BASE - 0.4), W_DIAG_THICK, W_CAP_H)
        # Right upper & lower arms
        g.cubic_curve((22.4, CAP_TOP + 0.4), (18.4, CAP_TOP + 4.5), (16.2, CAP_MID - 0.3), (cx + 0.6, CAP_MID), W_DIAG_THIN * 1.12, W_CAP_H)
        g.cubic_curve((cx + 0.6, CAP_MID), (16.4, CAP_MID + 0.6), (18.8, BASE - 4.5), (22.8, BASE - 0.4), W_DIAG_THICK, W_CAP_H)
        # Wedge serifs on outer arm tips
        g.wedge_serif(3.8, CAP_TOP, 1.3, "top", "both", 1.5, 1.6, 0.7)
        g.wedge_serif(22.2, CAP_TOP, 1.3, "top", "both", 1.5, 1.6, 0.7)
        g.wedge_serif(3.4, BASE, 1.4, "bot", "both", 1.6, 1.7, 0.7)
        g.wedge_serif(22.6, BASE, 1.4, "bot", "both", 1.6, 1.7, 0.7)
    reg("Ж", "CYR_ZHE", 26, 25, cyr_zhe)

    def cyr_ze(g: GlyphCanvas):
        cx = 9.0
        g.ellipse_arc(cx, 12.6, 5.4, 4.9, -150, 90, W_CAP_V * 0.94, W_CAP_H, 32)
        g.ellipse_arc(cx + 0.4, 24.4, 6.2, 5.8, -90, 155, W_CAP_V, W_CAP_H, 34)
        g.bar(6.8, cx + 1.2, 18.0, W_CAP_H)
    reg("З", "CYR_ZE", 18, 18, cyr_ze)

    def cyr_i(g: GlyphCanvas):
        g.stem(4.8, CAP_TOP, BASE, W_CAP_V, "both", "both")
        g.stem(16.2, CAP_TOP, BASE, W_CAP_V, "both", "both")
        g.diag(15.6, CAP_TOP + 1.0, 5.4, BASE - 1.0, W_DIAG_THIN * 1.15)
    reg("И", "CYR_I", 21, 20, cyr_i)

    def cyr_short_i(g: GlyphCanvas):
        cyr_i(g)
        g.breve(10.5, 5.3, rx=4.4, ry=2.7, w=1.55)
    reg("Й", "CYR_SHORT_I", 21, 20, cyr_short_i)

    reg("К", "CYR_KA", 20, 19, lambda g: draw_cap_K(g, 20))

    def cyr_el(g: GlyphCanvas):
        # True classical Cyrillic Л: upright right stem + sweeping curved left leg with finial!
        g.stem(15.8, CAP_TOP, BASE, W_CAP_V, "right", "both")
        g.bar(7.2, 16.0, CAP_TOP + W_CAP_H * 0.5, W_CAP_H)
        g.cubic_curve(
            (8.2, CAP_TOP + 0.6),
            (7.9, 19.5),
            (6.8, 29.8),
            (3.0, BASE - 1.0),
            w_v=W_CAP_V * 0.96,
            w_h=W_CAP_H * 1.05,
            steps=36,
        )
        # Classical drop/wedge finial at lower-left foot
        g.circle(3.1, BASE - 1.4, 1.45)
    reg("Л", "CYR_EL", 20, 20, cyr_el)

    reg("М", "CYR_EM", 23, 23, lambda g: draw_cap_M(g, 23))
    reg("Н", "CYR_EN", 21, 20, lambda g: draw_cap_H(g, 21))
    reg("О", "CYR_O", 22, 21, lambda g: draw_cap_O(g, 22))

    def cyr_pe(g: GlyphCanvas):
        g.stem(4.8, CAP_TOP, BASE, W_CAP_V, "left", "both")
        g.stem(16.2, CAP_TOP, BASE, W_CAP_V, "right", "both")
        g.bar(4.6, 16.4, CAP_TOP + W_CAP_H * 0.5, W_CAP_H)
    reg("П", "CYR_PE", 21, 20, cyr_pe)

    reg("Р", "CYR_ER", 19, 18, lambda g: draw_cap_P(g, 19))
    reg("С", "CYR_ES", 20, 19, lambda g: draw_cap_C(g, 20))
    reg("Т", "CYR_TE", 20, 19, lambda g: draw_cap_T(g, 20))

    def cyr_u(g: GlyphCanvas):
        # Classical Cyrillic У: graceful upper V merging into curved sweeping tail
        g.diag(4.0, CAP_TOP, 10.6, 20.6, W_DIAG_THICK, "both", "none", 0.9)
        g.cubic_curve(
            (16.4, CAP_TOP + 0.3),
            (12.2, 18.5),
            (8.6, 29.5),
            (3.4, BASE - 0.8),
            w_v=W_DIAG_THIN * 1.18,
            w_h=W_CAP_H,
            steps=36,
        )
        g.wedge_serif(16.2, CAP_TOP, 1.3, "top", "both", 1.7, 1.8, 0.7)
        g.circle(3.5, BASE - 1.35, 1.45)
    reg("У", "CYR_U", 20, 19, cyr_u)

    def cyr_ef(g: GlyphCanvas):
        cx = 12.0
        g.stem(cx, CAP_TOP - 0.5, BASE + 0.5, W_CAP_V, "both", "both")
        cy = 0.5 * (CAP_TOP + BASE)
        g.ellipse_arc(cx, cy, 8.2, 7.6, 0, 360, W_CAP_V * 0.96, W_CAP_H, 48)
    reg("Ф", "CYR_EF", 24, 23, cyr_ef)

    reg("Х", "CYR_HA", 20, 19, lambda g: draw_cap_X(g, 20))

    def cyr_tse(g: GlyphCanvas):
        # Crisp Ц: twin vertical stems, baseline bridge, clear downward-right descender tail!
        g.stem(4.8, CAP_TOP, BASE - 0.4, W_CAP_V, "both", "left")
        g.stem(15.6, CAP_TOP, BASE - 0.4, W_CAP_V, "both", "none")
        g.bar(4.6, 19.2, BASE - W_CAP_H * 0.55, W_CAP_H * 1.12)
        g.poly([(16.8, BASE - 1.3), (19.2, BASE - 1.3), (19.2, DESC - 0.6), (17.4, DESC - 0.4)])
    reg("Ц", "CYR_TSE", 22, 21, cyr_tse)

    def cyr_che(g: GlyphCanvas):
        g.stem(15.8, CAP_TOP, BASE, W_CAP_V, "both", "both")
        g.stem(4.8, CAP_TOP, 16.5, W_CAP_V, "both", "none")
        g.cubic_curve((4.8, 15.6), (4.8, 21.8), (8.6, 22.0), (15.8, 20.6), W_CAP_V * 0.9, W_CAP_H * 1.1)
    reg("Ч", "CYR_CHE", 20, 19, cyr_che)

    def cyr_sha(g: GlyphCanvas):
        g.stem(4.4, CAP_TOP, BASE, W_CAP_V * 0.92, "both", "left", 0.85)
        g.stem(12.5, CAP_TOP, BASE, W_CAP_V * 0.92, "both", "none", 0.85)
        g.stem(20.6, CAP_TOP, BASE, W_CAP_V * 0.92, "both", "right", 0.85)
        g.bar(4.2, 20.8, BASE - W_CAP_H * 0.55, W_CAP_H * 1.1)
    reg("Ш", "CYR_SHA", 25, 24, cyr_sha)

    def cyr_shcha(g: GlyphCanvas):
        # Crisp Щ: three balanced stems + unmistakable right-side descender tail!
        g.stem(4.4, CAP_TOP, BASE - 0.4, W_CAP_V * 0.92, "both", "left", 0.85)
        g.stem(12.2, CAP_TOP, BASE - 0.4, W_CAP_V * 0.92, "both", "none", 0.85)
        g.stem(20.0, CAP_TOP, BASE - 0.4, W_CAP_V * 0.92, "both", "none", 0.85)
        g.bar(4.2, 23.6, BASE - W_CAP_H * 0.55, W_CAP_H * 1.12)
        g.poly([(21.2, BASE - 1.3), (23.6, BASE - 1.3), (23.6, DESC - 0.6), (21.8, DESC - 0.4)])
    reg("Щ", "CYR_SHCHA", 26, 25, cyr_shcha)

    def cyr_hard(g: GlyphCanvas):
        g.bar(2.0, 7.6, CAP_TOP + W_CAP_H * 0.5, W_CAP_H, left_beak=2.3)
        g.stem(7.4, CAP_TOP, BASE, W_CAP_V, "right", "left")
        g.bowl_right(7.4, 20.0, CAP_MID - 1.0, BASE, W_CAP_V, W_CAP_H)
    reg("Ъ", "CYR_HARD", 22, 21, cyr_hard)

    def cyr_yeri(g: GlyphCanvas):
        g.stem(4.6, CAP_TOP, BASE, W_CAP_V * 0.94, "both", "left", 0.88)
        g.bowl_right(4.6, 15.6, CAP_MID - 1.0, BASE, W_CAP_V * 0.94, W_CAP_H)
        g.stem(19.6, CAP_TOP, BASE, W_CAP_V * 0.94, "both", "both", 0.88)
    reg("Ы", "CYR_YERI", 24, 23, cyr_yeri)

    def cyr_soft(g: GlyphCanvas):
        g.stem(4.8, CAP_TOP, BASE, W_CAP_V, "both", "left")
        g.bowl_right(4.8, 17.6, CAP_MID - 1.0, BASE, W_CAP_V, W_CAP_H)
    reg("Ь", "CYR_SOFT", 20, 19, cyr_soft)

    def cyr_e_rev(g: GlyphCanvas):
        cx = 9.0
        cy = 0.5 * (CAP_TOP + BASE)
        rx = 7.4
        ry = 0.5 * (BASE - CAP_TOP) - W_CAP_H * 0.5
        g.ellipse_arc(cx, cy, rx, ry, -140, 140, W_CAP_V * 1.04, W_CAP_H, 46)
        g.bar(8.2, cx + rx - 0.5, CAP_MID, W_CAP_H)
    reg("Э", "CYR_E_REV", 19, 19, cyr_e_rev)

    def cyr_yu(g: GlyphCanvas):
        g.stem(4.4, CAP_TOP, BASE, W_CAP_V * 0.94, "both", "both", 0.88)
        g.bar(4.4, 9.8, CAP_MID, W_CAP_H)
        cy = 0.5 * (CAP_TOP + BASE)
        g.ellipse_arc(16.0, cy, 6.2, 0.5 * (BASE - CAP_TOP) - W_CAP_H * 0.5, 0, 360, W_CAP_V * 0.96, W_CAP_H, 48)
    reg("Ю", "CYR_YU", 25, 24, cyr_yu)

    def cyr_ya(g: GlyphCanvas):
        g.stem(15.4, CAP_TOP, BASE, W_CAP_V, "right", "both")
        g.bowl_left(3.2, 15.4, CAP_TOP, CAP_MID + 1.4, W_CAP_V * 0.96, W_CAP_H)
        g.diag(10.6, CAP_MID + 0.6, 3.6, BASE, W_DIAG_THICK, "none", "both", 0.9)
    reg("Я", "CYR_YA", 20, 19, cyr_ya)

    # ==================== CYRILLIC LOWERCASE (а-я + ё) ====================
    def draw_low_a(g: GlyphCanvas, w: int):
        # True classical serif lowercase 'a' (double-story bowl + overarching top hook)
        g.cubic_curve((4.0, X_TOP + 2.6), (5.5, X_TOP - 0.2), (12.2, X_TOP - 0.2), (12.4, X_TOP + 4.4), W_LOW_V * 0.95, W_LOW_H)
        g.circle(4.3, X_TOP + 3.0, 1.15)
        g.stem(12.4, X_TOP + 4.0, BASE - 0.8, W_LOW_V, "none", "right", 0.72)
        g.cubic_curve((12.4, 21.0), (4.6, 20.8), (3.0, 24.4), (3.2, 27.0), W_LOW_V * 0.95, W_LOW_H)
        g.cubic_curve((3.2, 27.0), (3.4, BASE + 0.4), (8.6, BASE + 0.4), (12.4, 27.8), W_LOW_V * 0.9, W_LOW_H)
    reg("а", "CYR_a", 16, 15, lambda g: draw_low_a(g, 16))

    def cyr_low_be(g: GlyphCanvas):
        # Authentic Russian lowercase 'б' with rising curved neck & finial!
        cx = 8.4
        cy = 24.6
        g.ellipse_arc(cx, cy, 5.2, 5.6, 0, 360, W_LOW_V, W_LOW_H, 40)
        g.cubic_curve((3.2, 24.4), (2.8, 12.6), (5.4, 8.6), (13.6, 7.6), W_LOW_V * 0.96, W_LOW_H * 1.15, 32)
        g.circle(13.6, 7.5, 1.05)
    reg("б", "CYR_be", 16, 15, cyr_low_be)

    def cyr_low_ve(g: GlyphCanvas):
        g.stem(4.0, X_TOP, BASE, W_LOW_V, "left", "left", 0.78)
        g.bowl_right(4.0, 13.6, X_TOP, X_MID + 0.5, W_LOW_V * 0.88, W_LOW_H)
        g.bowl_right(4.0, 14.4, X_MID - 0.6, BASE, W_LOW_V * 0.96, W_LOW_H)
    reg("в", "CYR_ve", 16, 15, cyr_low_ve)

    def cyr_low_ge(g: GlyphCanvas):
        g.stem(4.2, X_TOP, BASE, W_LOW_V, "left", "both", 0.78)
        g.bar(4.2, 12.8, X_TOP + W_LOW_H * 0.5, W_LOW_H, right_beak=2.2)
    reg("г", "CYR_ge", 15, 14, cyr_low_ge)

    def cyr_low_de(g: GlyphCanvas):
        # Lowercase д with unmistakable baseline bridge & twin descender legs!
        g.bar(5.6, 14.0, X_TOP + W_LOW_H * 0.5, W_LOW_H)
        g.stem(13.4, X_TOP, BASE - 0.5, W_LOW_V, "right", "none", 0.75)
        g.cubic_curve((6.4, X_TOP + 0.4), (6.2, 22.5), (5.5, 28.0), (3.8, BASE - 0.7), W_LOW_V * 0.92, W_LOW_H)
        g.bar(1.8, 16.2, BASE - W_LOW_H * 0.55, W_LOW_H * 1.1)
        g.poly([(1.8, BASE - 1.0), (3.9, BASE - 1.0), (3.4, DESC - 1.2), (1.8, DESC - 1.5)])
        g.poly([(14.1, BASE - 1.0), (16.2, BASE - 1.0), (16.2, DESC - 1.5), (14.6, DESC - 1.2)])
    reg("д", "CYR_de", 18, 18, cyr_low_de)

    def draw_low_e(g: GlyphCanvas):
        cx, cy = 8.2, 22.5
        g.ellipse_arc(cx, cy, 5.2, 7.6, 40, 355, W_LOW_V, W_LOW_H, 42)
        g.bar(3.4, 13.4, 21.8, W_LOW_H)
    reg("е", "CYR_ie", 16, 15, draw_low_e)

    def cyr_low_io(g: GlyphCanvas):
        draw_low_e(g)
        g.dieresis(8.2, 9.6, spread=2.7, r=1.42)
    reg("ё", "CYR_io", 16, 15, cyr_low_io)

    def cyr_low_zhe(g: GlyphCanvas):
        cx = 10.5
        g.stem(cx, X_TOP, BASE, W_LOW_V, "both", "both", 0.75)
        g.cubic_curve((3.0, X_TOP + 0.3), (6.0, X_TOP + 3.2), (7.8, X_MID - 0.2), (cx - 0.5, X_MID), W_LOW_V * 0.9, W_LOW_H)
        g.cubic_curve((cx - 0.5, X_MID), (7.6, X_MID + 0.4), (5.8, BASE - 3.2), (2.6, BASE - 0.3), W_LOW_V * 0.94, W_LOW_H)
        g.cubic_curve((18.0, X_TOP + 0.3), (15.0, X_TOP + 3.2), (13.2, X_MID - 0.2), (cx + 0.5, X_MID), W_LOW_V * 0.85, W_LOW_H)
        g.cubic_curve((cx + 0.5, X_MID), (13.4, X_MID + 0.4), (15.2, BASE - 3.2), (18.4, BASE - 0.3), W_LOW_V * 0.94, W_LOW_H)
        g.wedge_serif(3.1, X_TOP, 1.1, "top", "both", 1.2, 1.3, 0.6)
        g.wedge_serif(17.9, X_TOP, 1.1, "top", "both", 1.2, 1.3, 0.6)
        g.wedge_serif(2.8, BASE, 1.1, "bot", "both", 1.2, 1.3, 0.6)
        g.wedge_serif(18.2, BASE, 1.1, "bot", "both", 1.2, 1.3, 0.6)
    reg("ж", "CYR_zhe", 21, 20, cyr_low_zhe)

    def cyr_low_ze(g: GlyphCanvas):
        cx = 7.2
        g.ellipse_arc(cx, 18.0, 4.1, 3.4, -150, 90, W_LOW_V * 0.88, W_LOW_H, 28)
        g.ellipse_arc(cx + 0.3, 26.2, 4.7, 4.1, -90, 155, W_LOW_V * 0.96, W_LOW_H, 30)
        g.bar(5.4, cx + 1.0, 21.8, W_LOW_H)
    reg("з", "CYR_ze", 15, 14, cyr_low_ze)

    def cyr_low_i(g: GlyphCanvas):
        g.stem(4.0, X_TOP, BASE, W_LOW_V, "both", "both", 0.78)
        g.stem(13.0, X_TOP, BASE, W_LOW_V, "both", "both", 0.78)
        g.diag(12.5, X_TOP + 0.8, 4.5, BASE - 0.8, W_LOW_H * 1.15)
    reg("и", "CYR_i", 17, 16, cyr_low_i)

    def cyr_low_short_i(g: GlyphCanvas):
        cyr_low_i(g)
        g.breve(8.5, 11.4, rx=3.7, ry=2.3, w=1.42)
    reg("й", "CYR_short_i", 17, 16, cyr_low_short_i)

    def cyr_low_ka(g: GlyphCanvas):
        g.stem(4.0, X_TOP, BASE, W_LOW_V, "both", "both", 0.78)
        g.diag(13.2, X_TOP, 4.8, X_MID + 0.6, W_LOW_H * 1.15, "both", "none", 0.7)
        g.diag(6.8, X_MID - 1.2, 13.6, BASE, W_LOW_V * 0.96, "none", "both", 0.75)
    reg("к", "CYR_ka", 16, 15, cyr_low_ka)

    def cyr_low_el(g: GlyphCanvas):
        g.stem(12.8, X_TOP, BASE, W_LOW_V, "right", "both", 0.78)
        g.bar(6.0, 13.0, X_TOP + W_LOW_H * 0.5, W_LOW_H)
        g.cubic_curve((6.8, X_TOP + 0.5), (6.5, 22.8), (5.6, 29.8), (2.6, BASE - 0.9), W_LOW_V * 0.94, W_LOW_H)
        g.circle(2.7, BASE - 1.25, 1.25)
    reg("л", "CYR_el", 16, 16, cyr_low_el)

    def cyr_low_em(g: GlyphCanvas):
        cx = 10.0
        g.stem(3.8, X_TOP, BASE, W_LOW_V * 0.9, "left", "both", 0.72)
        g.stem(16.2, X_TOP, BASE, W_LOW_V * 0.94, "right", "both", 0.72)
        g.diag(4.0, X_TOP, cx, BASE - 2.2, W_LOW_V * 0.88)
        g.diag(16.0, X_TOP, cx, BASE - 2.2, W_LOW_H * 1.1)
    reg("м", "CYR_em", 20, 19, cyr_low_em)

    def cyr_low_en(g: GlyphCanvas):
        g.stem(4.0, X_TOP, BASE, W_LOW_V, "both", "both", 0.78)
        g.stem(13.0, X_TOP, BASE, W_LOW_V, "both", "both", 0.78)
        g.bar(4.0, 13.0, X_MID, W_LOW_H)
    reg("н", "CYR_en", 17, 16, cyr_low_en)

    def draw_low_o(g: GlyphCanvas):
        g.ellipse_arc(8.5, 22.5, 5.4, 7.7, 0, 360, W_LOW_V, W_LOW_H, 44)
    reg("о", "CYR_o", 17, 16, draw_low_o)

    def cyr_low_pe(g: GlyphCanvas):
        g.stem(4.0, X_TOP, BASE, W_LOW_V, "left", "both", 0.78)
        g.stem(13.0, X_TOP, BASE, W_LOW_V, "right", "both", 0.78)
        g.bar(3.8, 13.2, X_TOP + W_LOW_H * 0.5, W_LOW_H)
    reg("п", "CYR_pe", 17, 16, cyr_low_pe)

    def draw_low_p(g: GlyphCanvas):
        g.stem(4.2, X_TOP, DESC, W_LOW_V, "left", "both", 0.78)
        g.ellipse_arc(9.4, 22.5, 4.8, 7.5, -110, 110, W_LOW_V, W_LOW_H, 36)
        g.bar(4.2, 9.6, X_TOP + W_LOW_H * 0.5, W_LOW_H)
        g.bar(4.2, 9.6, BASE - W_LOW_H * 0.5, W_LOW_H)
    reg("р", "CYR_er", 16, 15, draw_low_p)

    def draw_low_c(g: GlyphCanvas):
        cx, cy = 8.6, 22.5
        g.ellipse_arc(cx, cy, 5.2, 7.6, 44, 316, W_LOW_V, W_LOW_H, 40)
        g.circle(cx + 5.2 * math.cos(math.radians(316)), cy + 7.6 * math.sin(math.radians(316)), 1.15)
    reg("с", "CYR_es", 15, 14, draw_low_c)

    def cyr_low_te(g: GlyphCanvas):
        g.stem(8.0, X_TOP, BASE, W_LOW_V, "none", "both", 0.78)
        g.bar(2.0, 14.0, X_TOP + W_LOW_H * 0.5, W_LOW_H, left_beak=2.0, right_beak=2.0)
    reg("т", "CYR_te", 16, 15, cyr_low_te)

    def draw_low_y(g: GlyphCanvas):
        g.diag(3.2, X_TOP, 8.2, 29.8, W_LOW_V * 0.96, "both", "none", 0.72)
        g.cubic_curve((13.2, X_TOP + 0.3), (9.8, 25.0), (7.6, 36.4), (3.0, DESC - 0.6), W_LOW_H * 1.18, W_LOW_H, 34)
        g.wedge_serif(13.0, X_TOP, 1.1, "top", "both", 1.3, 1.4, 0.6)
        g.circle(3.1, DESC - 1.0, 1.25)
    reg("у", "CYR_u", 16, 15, draw_low_y)

    def cyr_low_ef(g: GlyphCanvas):
        cx = 10.0
        g.stem(cx, 9.5, DESC, W_LOW_V, "both", "both", 0.75)
        g.ellipse_arc(cx, 22.5, 6.8, 7.2, 0, 360, W_LOW_V * 0.92, W_LOW_H, 44)
    reg("ф", "CYR_ef", 20, 19, cyr_low_ef)

    def draw_low_x(g: GlyphCanvas):
        g.diag(3.2, X_TOP, 12.8, BASE, W_LOW_V * 0.96, "both", "both", 0.72)
        g.diag(12.8, X_TOP, 3.2, BASE, W_LOW_H * 1.12, "both", "both", 0.72)
    reg("х", "CYR_ha", 16, 15, draw_low_x)

    def cyr_low_tse(g: GlyphCanvas):
        g.stem(4.0, X_TOP, BASE - 0.4, W_LOW_V, "both", "left", 0.75)
        g.stem(12.6, X_TOP, BASE - 0.4, W_LOW_V, "both", "none", 0.75)
        g.bar(3.8, 15.6, BASE - W_LOW_H * 0.55, W_LOW_H * 1.1)
        g.poly([(13.5, BASE - 1.1), (15.6, BASE - 1.1), (15.6, DESC - 1.0), (14.0, DESC - 0.8)])
    reg("ц", "CYR_tse", 18, 17, cyr_low_tse)

    def cyr_low_che(g: GlyphCanvas):
        g.stem(12.8, X_TOP, BASE, W_LOW_V, "both", "both", 0.75)
        g.stem(4.0, X_TOP, 20.6, W_LOW_V, "both", "none", 0.75)
        g.cubic_curve((4.0, 20.0), (4.0, 24.4), (7.0, 24.4), (12.8, 23.2), W_LOW_V * 0.88, W_LOW_H * 1.1)
    reg("ч", "CYR_che", 16, 15, cyr_low_che)

    def cyr_low_sha(g: GlyphCanvas):
        g.stem(3.8, X_TOP, BASE, W_LOW_V * 0.88, "both", "left", 0.7)
        g.stem(10.4, X_TOP, BASE, W_LOW_V * 0.88, "both", "none", 0.7)
        g.stem(17.0, X_TOP, BASE, W_LOW_V * 0.88, "both", "right", 0.7)
        g.bar(3.6, 17.2, BASE - W_LOW_H * 0.55, W_LOW_H * 1.08)
    reg("ш", "CYR_sha", 21, 20, cyr_low_sha)

    def cyr_low_shcha(g: GlyphCanvas):
        g.stem(3.8, X_TOP, BASE - 0.4, W_LOW_V * 0.88, "both", "left", 0.7)
        g.stem(10.2, X_TOP, BASE - 0.4, W_LOW_V * 0.88, "both", "none", 0.7)
        g.stem(16.6, X_TOP, BASE - 0.4, W_LOW_V * 0.88, "both", "none", 0.7)
        g.bar(3.6, 19.6, BASE - W_LOW_H * 0.55, W_LOW_H * 1.1)
        g.poly([(17.5, BASE - 1.1), (19.6, BASE - 1.1), (19.6, DESC - 1.0), (18.0, DESC - 0.8)])
    reg("щ", "CYR_shcha", 22, 21, cyr_low_shcha)

    def cyr_low_hard(g: GlyphCanvas):
        g.bar(1.8, 6.2, X_TOP + W_LOW_H * 0.5, W_LOW_H, left_beak=1.8)
        g.stem(6.0, X_TOP, BASE, W_LOW_V, "right", "left", 0.74)
        g.bowl_right(6.0, 16.0, X_MID - 0.6, BASE, W_LOW_V * 0.94, W_LOW_H)
    reg("ъ", "CYR_hard", 18, 17, cyr_low_hard)

    def cyr_low_yeri(g: GlyphCanvas):
        g.stem(3.8, X_TOP, BASE, W_LOW_V * 0.9, "both", "left", 0.72)
        g.bowl_right(3.8, 12.8, X_MID - 0.6, BASE, W_LOW_V * 0.9, W_LOW_H)
        g.stem(16.2, X_TOP, BASE, W_LOW_V * 0.9, "both", "both", 0.72)
    reg("ы", "CYR_yeri", 20, 19, cyr_low_yeri)

    def cyr_low_soft(g: GlyphCanvas):
        g.stem(4.0, X_TOP, BASE, W_LOW_V, "both", "left", 0.75)
        g.bowl_right(4.0, 14.2, X_MID - 0.6, BASE, W_LOW_V * 0.95, W_LOW_H)
    reg("ь", "CYR_soft", 16, 15, cyr_low_soft)

    def cyr_low_e_rev(g: GlyphCanvas):
        cx, cy = 7.4, 22.5
        g.ellipse_arc(cx, cy, 5.2, 7.6, -138, 138, W_LOW_V, W_LOW_H, 40)
        g.bar(6.8, cx + 4.8, X_MID, W_LOW_H)
    reg("э", "CYR_e_rev", 15, 14, cyr_low_e_rev)

    def cyr_low_yu(g: GlyphCanvas):
        g.stem(3.8, X_TOP, BASE, W_LOW_V * 0.9, "both", "both", 0.72)
        g.bar(3.8, 8.2, X_MID, W_LOW_H)
        g.ellipse_arc(13.2, 22.5, 4.9, 7.6, 0, 360, W_LOW_V * 0.92, W_LOW_H, 42)
    reg("ю", "CYR_yu", 20, 19, cyr_low_yu)

    def cyr_low_ya(g: GlyphCanvas):
        g.stem(12.6, X_TOP, BASE, W_LOW_V, "right", "both", 0.75)
        g.bowl_left(2.8, 12.6, X_TOP, X_MID + 1.0, W_LOW_V * 0.92, W_LOW_H)
        g.diag(8.6, X_MID + 0.4, 3.0, BASE, W_LOW_V * 0.95, "none", "both", 0.74)
    reg("я", "CYR_ya", 16, 15, cyr_low_ya)

    # ==================== LATIN UPPERCASE (A-Z) ====================
    reg("A", "LAT_A", 20, 20, lambda g: draw_cap_A(g, 20))
    reg("B", "LAT_B", 19, 19, lambda g: draw_cap_B(g, 19))
    reg("C", "LAT_C", 20, 19, lambda g: draw_cap_C(g, 20))

    def lat_D(g: GlyphCanvas):
        g.stem(4.8, CAP_TOP, BASE, W_CAP_V, "left", "left")
        g.bowl_right(4.8, 19.0, CAP_TOP, BASE, W_CAP_V * 1.04, W_CAP_H)
    reg("D", "LAT_D", 21, 20, lat_D)

    reg("E", "LAT_E", 19, 18, lambda g: draw_cap_E(g, 19))

    def lat_F(g: GlyphCanvas):
        g.stem(4.8, CAP_TOP, BASE, W_CAP_V, "left", "both")
        g.bar(4.8, 15.8, CAP_TOP + W_CAP_H * 0.5, W_CAP_H, right_beak=2.5)
        g.bar(4.8, 13.8, CAP_MID, W_CAP_H, right_beak=1.4)
    reg("F", "LAT_F", 18, 17, lat_F)

    def lat_G(g: GlyphCanvas):
        # Signature majestic PROJECT GENESIS 'G'!
        cx, cy = 11.4, 0.5 * (CAP_TOP + BASE)
        rx, ry = 8.4, 0.5 * (BASE - CAP_TOP) - W_CAP_H * 0.5
        g.ellipse_arc(cx, cy, rx, ry, 28, 322, W_CAP_V * 1.06, W_CAP_H, 52)
        # Upper serif beak
        a_top = math.radians(322)
        tx, ty = cx + rx * math.cos(a_top), cy + ry * math.sin(a_top)
        g.poly([(tx - 0.5, ty - 1.6), (tx + 1.3, ty - 1.4), (tx + 1.3, ty + 2.8), (tx - 0.8, ty + 0.9)])
        # Crisp spur stem & horizontal inward crossbar
        g.stem(18.0, CAP_MID + 0.4, BASE - 1.6, W_CAP_V * 0.94, "both", "none", 0.78)
        g.bar(13.2, 19.6, CAP_MID + 0.6, W_CAP_H)
    reg("G", "LAT_G", 22, 21, lat_G)

    reg("H", "LAT_H", 21, 20, lambda g: draw_cap_H(g, 21))

    def lat_I(g: GlyphCanvas):
        g.stem(5.5, CAP_TOP, BASE, W_CAP_V, "both", "both", 1.08)
    reg("I", "LAT_I", 11, 11, lat_I)

    def lat_J(g: GlyphCanvas):
        g.stem(11.6, CAP_TOP, 25.0, W_CAP_V, "both", "none")
        g.ellipse_arc(7.4, 24.8, 4.2, 5.4, 0, 155, W_CAP_V * 0.95, W_CAP_H, 28)
        g.circle(3.4, 27.6, 1.35)
    reg("J", "LAT_J", 16, 15, lat_J)

    reg("K", "LAT_K", 20, 19, lambda g: draw_cap_K(g, 20))

    def lat_L(g: GlyphCanvas):
        g.stem(4.8, CAP_TOP, BASE, W_CAP_V, "both", "left")
        g.bar(4.8, 16.0, BASE - W_CAP_H * 0.5, W_CAP_H, right_beak=-2.8)
    reg("L", "LAT_L", 18, 17, lat_L)

    reg("M", "LAT_M", 23, 23, lambda g: draw_cap_M(g, 23))

    def lat_N(g: GlyphCanvas):
        g.stem(4.8, CAP_TOP, BASE, W_CAP_V * 0.94, "left", "both")
        g.stem(16.2, CAP_TOP, BASE, W_CAP_V * 0.94, "both", "none")
        g.diag(5.2, CAP_TOP + 0.6, 15.8, BASE - 0.6, W_DIAG_THICK)
    reg("N", "LAT_N", 21, 20, lat_N)

    reg("O", "LAT_O", 22, 21, lambda g: draw_cap_O(g, 22))
    reg("P", "LAT_P", 19, 18, lambda g: draw_cap_P(g, 19))

    def lat_Q(g: GlyphCanvas):
        draw_cap_O(g, 22)
        g.cubic_curve((11.6, 26.8), (14.4, 31.8), (17.2, 35.6), (20.6, 35.6), W_CAP_V * 0.9, W_CAP_H * 1.1)
    reg("Q", "LAT_Q", 22, 21, lat_Q)

    def lat_R(g: GlyphCanvas):
        g.stem(4.8, CAP_TOP, BASE, W_CAP_V, "left", "both")
        g.bowl_right(4.8, 16.8, CAP_TOP, CAP_MID + 1.0, W_CAP_V * 0.96, W_CAP_H)
        g.diag(10.6, CAP_MID + 0.2, 17.2, BASE, W_DIAG_THICK, "none", "both", 0.9)
    reg("R", "LAT_R", 20, 19, lat_R)

    def lat_S(g: GlyphCanvas):
        # Refined classical serif 'S' for GENESIS wordmark!
        g.cubic_curve((15.4, 10.6), (14.4, 6.8), (5.0, 6.8), (4.6, 12.6), W_CAP_V * 0.96, W_CAP_H)
        g.cubic_curve((4.6, 12.6), (4.4, 17.4), (16.4, 18.4), (16.4, 24.4), W_CAP_V * 1.08, W_CAP_H * 1.12)
        g.cubic_curve((16.4, 24.4), (16.4, 31.6), (5.2, 31.6), (3.8, 26.6), W_CAP_V * 0.98, W_CAP_H)
        # Upper & lower wedge terminal accents
        g.poly([(14.2, 8.2), (16.0, 7.6), (16.2, 11.8), (14.4, 11.0)])
        g.poly([(3.4, 25.4), (5.2, 26.2), (4.8, 30.2), (3.2, 29.8)])
    reg("S", "LAT_S", 20, 19, lat_S)

    reg("T", "LAT_T", 20, 19, lambda g: draw_cap_T(g, 20))

    def lat_U(g: GlyphCanvas):
        g.stem(4.8, CAP_TOP, 23.0, W_CAP_V, "both", "none")
        g.stem(16.2, CAP_TOP, 23.0, W_CAP_V * 0.94, "both", "none")
        g.ellipse_arc(10.5, 22.8, 5.7, 7.4, 0, 180, W_CAP_V * 0.95, W_CAP_H, 36)
    reg("U", "LAT_U", 21, 20, lat_U)

    def lat_V(g: GlyphCanvas):
        g.diag(3.8, CAP_TOP, 10.0, BASE, W_DIAG_THICK, "both", "none", 0.92)
        g.diag(16.2, CAP_TOP, 10.0, BASE, W_DIAG_THIN * 1.05, "both", "none", 0.9)
    reg("V", "LAT_V", 20, 19, lat_V)

    def lat_W(g: GlyphCanvas):
        g.diag(3.4, CAP_TOP, 7.8, BASE, W_DIAG_THICK * 0.92, "both", "none", 0.84)
        g.diag(12.2, CAP_TOP + 1.0, 7.8, BASE, W_DIAG_THIN)
        g.diag(12.2, CAP_TOP + 1.0, 16.6, BASE, W_DIAG_THICK * 0.92)
        g.diag(21.0, CAP_TOP, 16.6, BASE, W_DIAG_THIN, "both", "none", 0.84)
    reg("W", "LAT_W", 24, 24, lat_W)

    reg("X", "LAT_X", 20, 19, lambda g: draw_cap_X(g, 20))

    def lat_Y(g: GlyphCanvas):
        g.diag(3.6, CAP_TOP, 10.0, 19.6, W_DIAG_THICK, "both", "none", 0.9)
        g.diag(16.4, CAP_TOP, 10.0, 19.6, W_DIAG_THIN * 1.08, "both", "none", 0.9)
        g.stem(10.0, 18.8, BASE, W_CAP_V, "none", "both")
    reg("Y", "LAT_Y", 20, 19, lat_Y)

    def lat_Z(g: GlyphCanvas):
        g.bar(3.4, 16.4, CAP_TOP + W_CAP_H * 0.5, W_CAP_H, left_beak=2.5)
        g.bar(3.2, 16.6, BASE - W_CAP_H * 0.5, W_CAP_H, right_beak=-2.6)
        g.diag(15.6, CAP_TOP + 0.8, 4.0, BASE - 0.8, W_DIAG_THICK)
    reg("Z", "LAT_Z", 20, 19, lat_Z)

    # ==================== LATIN LOWERCASE (a-z) ====================
    reg("a", "LAT_a", 16, 15, lambda g: draw_low_a(g, 16))

    def lat_low_b(g: GlyphCanvas):
        g.stem(4.2, CAP_TOP, BASE, W_LOW_V, "left", "left", 0.78)
        g.ellipse_arc(9.4, 22.5, 4.8, 7.5, -110, 110, W_LOW_V, W_LOW_H, 36)
        g.bar(4.2, 9.6, X_TOP + W_LOW_H * 0.5, W_LOW_H)
        g.bar(4.2, 9.6, BASE - W_LOW_H * 0.5, W_LOW_H)
    reg("b", "LAT_b", 16, 15, lat_low_b)

    reg("c", "LAT_c", 15, 14, draw_low_c)

    def lat_low_d(g: GlyphCanvas):
        g.stem(12.2, CAP_TOP, BASE, W_LOW_V, "left", "right", 0.78)
        g.ellipse_arc(7.2, 22.5, 4.8, 7.5, 70, 290, W_LOW_V, W_LOW_H, 36)
        g.bar(7.0, 12.2, X_TOP + W_LOW_H * 0.5, W_LOW_H)
        g.bar(7.0, 12.2, BASE - W_LOW_H * 0.5, W_LOW_H)
    reg("d", "LAT_d", 16, 15, lat_low_d)

    reg("e", "LAT_e", 16, 15, draw_low_e)

    def lat_low_f(g: GlyphCanvas):
        g.stem(6.4, 11.6, BASE, W_LOW_V, "none", "both", 0.8)
        g.cubic_curve((6.4, 12.0), (6.4, 6.8), (10.4, 6.8), (11.6, 8.6), W_LOW_V * 0.9, W_LOW_H)
        g.circle(11.4, 8.7, 1.1)
        g.bar(2.8, 10.6, X_TOP + 0.8, W_LOW_H)
    reg("f", "LAT_f", 13, 12, lat_low_f)

    def lat_low_g(g: GlyphCanvas):
        g.ellipse_arc(8.0, 19.4, 4.3, 4.6, 0, 360, W_LOW_V * 0.92, W_LOW_H, 36)
        g.cubic_curve((11.4, 15.8), (12.8, 14.2), (14.2, 14.2), (14.6, 15.2), W_LOW_H, W_LOW_H)
        g.cubic_curve((5.2, 23.6), (3.4, 25.4), (3.4, 28.4), (6.8, 29.0), W_LOW_V * 0.85, W_LOW_H)
        g.ellipse_arc(8.2, 33.8, 5.4, 3.8, 0, 360, W_LOW_V * 0.9, W_LOW_H, 36)
    reg("g", "LAT_g", 16, 15, lat_low_g)

    def lat_low_h(g: GlyphCanvas):
        g.stem(4.0, CAP_TOP, BASE, W_LOW_V, "left", "both", 0.78)
        g.cubic_curve((4.2, 18.6), (5.8, 13.8), (12.6, 13.8), (12.6, 18.8), W_LOW_V, W_LOW_H)
        g.stem(12.6, 18.4, BASE, W_LOW_V, "none", "both", 0.78)
    reg("h", "LAT_h", 17, 16, lat_low_h)

    def lat_low_i(g: GlyphCanvas):
        g.stem(4.8, X_TOP, BASE, W_LOW_V, "left", "both", 0.78)
        g.circle(4.8, 9.6, 1.4)
    reg("i", "LAT_i", 10, 9, lat_low_i)

    def lat_low_j(g: GlyphCanvas):
        g.stem(6.4, X_TOP, 31.8, W_LOW_V, "left", "none", 0.78)
        g.cubic_curve((6.4, 31.4), (6.4, DESC), (3.6, DESC), (2.2, 35.6), W_LOW_V * 0.9, W_LOW_H)
        g.circle(2.4, 35.6, 1.15)
        g.circle(6.4, 9.6, 1.4)
    reg("j", "LAT_j", 11, 10, lat_low_j)

    def lat_low_k(g: GlyphCanvas):
        g.stem(4.0, CAP_TOP, BASE, W_LOW_V, "left", "both", 0.78)
        g.diag(13.2, X_TOP, 4.8, X_MID + 0.6, W_LOW_H * 1.15, "both", "none", 0.7)
        g.diag(6.8, X_MID - 1.2, 13.6, BASE, W_LOW_V * 0.96, "none", "both", 0.75)
    reg("k", "LAT_k", 16, 15, lat_low_k)

    def lat_low_l(g: GlyphCanvas):
        g.stem(4.8, CAP_TOP, BASE, W_LOW_V, "left", "both", 0.8)
    reg("l", "LAT_l", 10, 9, lat_low_l)

    def lat_low_m(g: GlyphCanvas):
        g.stem(3.6, X_TOP, BASE, W_LOW_V * 0.92, "left", "both", 0.7)
        g.cubic_curve((3.8, 18.4), (5.2, 13.8), (11.0, 13.8), (11.0, 18.6), W_LOW_V * 0.92, W_LOW_H)
        g.stem(11.0, 18.2, BASE, W_LOW_V * 0.92, "none", "both", 0.7)
        g.cubic_curve((11.2, 18.4), (12.6, 13.8), (18.4, 13.8), (18.4, 18.6), W_LOW_V * 0.92, W_LOW_H)
        g.stem(18.4, 18.2, BASE, W_LOW_V * 0.92, "none", "both", 0.7)
    reg("m", "LAT_m", 22, 21, lat_low_m)

    def lat_low_n(g: GlyphCanvas):
        g.stem(4.0, X_TOP, BASE, W_LOW_V, "left", "both", 0.76)
        g.cubic_curve((4.2, 18.6), (5.8, 13.8), (12.6, 13.8), (12.6, 18.8), W_LOW_V, W_LOW_H)
        g.stem(12.6, 18.4, BASE, W_LOW_V, "none", "both", 0.76)
    reg("n", "LAT_n", 17, 16, lat_low_n)

    reg("o", "LAT_o", 17, 16, draw_low_o)
    reg("p", "LAT_p", 16, 15, draw_low_p)

    def lat_low_q(g: GlyphCanvas):
        g.stem(12.2, X_TOP, DESC, W_LOW_V, "right", "both", 0.78)
        g.ellipse_arc(7.2, 22.5, 4.8, 7.5, 70, 290, W_LOW_V, W_LOW_H, 36)
        g.bar(7.0, 12.2, X_TOP + W_LOW_H * 0.5, W_LOW_H)
        g.bar(7.0, 12.2, BASE - W_LOW_H * 0.5, W_LOW_H)
    reg("q", "LAT_q", 16, 15, lat_low_q)

    def lat_low_r(g: GlyphCanvas):
        g.stem(4.4, X_TOP, BASE, W_LOW_V, "left", "both", 0.78)
        g.cubic_curve((4.6, 19.0), (6.0, 13.8), (10.2, 13.8), (11.2, 15.6), W_LOW_V * 0.9, W_LOW_H)
        g.circle(10.8, 15.6, 1.2)
    reg("r", "LAT_r", 13, 12, lat_low_r)

    def lat_low_s(g: GlyphCanvas):
        g.cubic_curve((11.6, 16.6), (11.0, 13.8), (3.6, 13.8), (3.4, 18.0), W_LOW_V * 0.9, W_LOW_H)
        g.cubic_curve((3.4, 18.0), (3.4, 21.6), (12.2, 22.0), (12.2, 26.2), W_LOW_V, W_LOW_H * 1.08)
        g.cubic_curve((12.2, 26.2), (12.2, 31.4), (4.0, 31.4), (3.0, 28.0), W_LOW_V * 0.92, W_LOW_H)
    reg("s", "LAT_s", 15, 14, lat_low_s)

    def lat_low_t(g: GlyphCanvas):
        g.stem(5.8, 10.2, 27.6, W_LOW_V, "none", "none")
        g.cubic_curve((5.8, 27.2), (5.8, 31.2), (9.4, 31.2), (10.8, 29.6), W_LOW_V * 0.9, W_LOW_H)
        g.bar(2.4, 10.6, X_TOP + 0.8, W_LOW_H)
    reg("t", "LAT_t", 13, 12, lat_low_t)

    def lat_low_u(g: GlyphCanvas):
        g.stem(4.0, X_TOP, 25.8, W_LOW_V, "left", "none", 0.75)
        g.cubic_curve((4.0, 25.4), (4.0, 31.2), (10.8, 31.2), (12.6, 26.4), W_LOW_V * 0.95, W_LOW_H)
        g.stem(12.6, X_TOP, BASE, W_LOW_V, "left", "right", 0.75)
    reg("u", "LAT_u", 17, 16, lat_low_u)

    def lat_low_v(g: GlyphCanvas):
        g.diag(3.0, X_TOP, 8.0, BASE, W_LOW_V * 0.98, "both", "none", 0.72)
        g.diag(13.0, X_TOP, 8.0, BASE, W_LOW_H * 1.12, "both", "none", 0.72)
    reg("v", "LAT_v", 16, 15, lat_low_v)

    def lat_low_w(g: GlyphCanvas):
        g.diag(2.8, X_TOP, 6.4, BASE, W_LOW_V * 0.9, "both", "none", 0.68)
        g.diag(10.0, X_TOP + 0.8, 6.4, BASE, W_LOW_H * 1.05)
        g.diag(10.0, X_TOP + 0.8, 13.6, BASE, W_LOW_V * 0.9)
        g.diag(17.2, X_TOP, 13.6, BASE, W_LOW_H * 1.05, "both", "none", 0.68)
    reg("w", "LAT_w", 20, 19, lat_low_w)

    reg("x", "LAT_x", 16, 15, draw_low_x)
    reg("y", "LAT_y", 16, 15, draw_low_y)

    def lat_low_z(g: GlyphCanvas):
        g.bar(2.8, 12.6, X_TOP + W_LOW_H * 0.5, W_LOW_H, left_beak=1.8)
        g.bar(2.6, 12.8, BASE - W_LOW_H * 0.5, W_LOW_H, right_beak=-1.9)
        g.diag(12.0, X_TOP + 0.6, 3.4, BASE - 0.6, W_LOW_V * 0.96)
    reg("z", "LAT_z", 15, 14, lat_low_z)

    # ==================== TABULAR DIGITS (0-9, fixed advance = 16) ====================
    def dig_0(g: GlyphCanvas):
        g.ellipse_arc(8.5, 19.0, 5.4, 11.2, 0, 360, W_CAP_V * 0.96, W_CAP_H, 48)
    reg("0", "DIG_0", 17, 16, dig_0)

    def dig_1(g: GlyphCanvas):
        g.stem(8.8, CAP_TOP, BASE, W_CAP_V, "none", "both", 1.15)
        g.diag(8.8, CAP_TOP + 0.6, 4.4, CAP_TOP + 4.4, W_CAP_H * 1.1)
    reg("1", "DIG_1", 17, 16, dig_1)

    def dig_2(g: GlyphCanvas):
        g.ellipse_arc(8.2, 13.0, 5.2, 5.2, -165, 32, W_CAP_V * 0.94, W_CAP_H, 32)
        g.cubic_curve((12.6, 15.8), (10.6, 20.8), (6.0, 26.0), (3.0, BASE - 0.8), W_CAP_V * 0.95, W_CAP_H * 1.1, 28)
        g.bar(2.8, 14.0, BASE - W_CAP_H * 0.55, W_CAP_H * 1.12, right_beak=-2.2)
    reg("2", "DIG_2", 17, 16, dig_2)

    def dig_3(g: GlyphCanvas):
        g.ellipse_arc(8.0, 12.6, 5.0, 4.8, -155, 90, W_CAP_V * 0.92, W_CAP_H, 30)
        g.ellipse_arc(8.2, 24.4, 5.6, 5.8, -90, 158, W_CAP_V, W_CAP_H, 34)
        g.bar(6.2, 9.2, 18.0, W_CAP_H)
    reg("3", "DIG_3", 17, 16, dig_3)

    def dig_4(g: GlyphCanvas):
        g.stem(11.4, CAP_TOP, BASE, W_CAP_V, "none", "both", 0.92)
        g.diag(11.0, CAP_TOP + 0.6, 2.8, 23.6, W_DIAG_THIN * 1.15)
        g.bar(2.4, 14.6, 23.4, W_CAP_H * 1.05)
    reg("4", "DIG_4", 17, 16, dig_4)

    def dig_5(g: GlyphCanvas):
        g.bar(4.0, 13.8, CAP_TOP + W_CAP_H * 0.55, W_CAP_H * 1.08, right_beak=1.4)
        g.stem(4.8, CAP_TOP + 0.4, 18.6, W_CAP_V * 0.9, "none", "none")
        g.ellipse_arc(8.2, 23.6, 5.6, 6.6, -125, 155, W_CAP_V, W_CAP_H, 36)
    reg("5", "DIG_5", 17, 16, dig_5)

    def dig_6(g: GlyphCanvas):
        g.ellipse_arc(8.6, 24.2, 5.2, 6.0, 0, 360, W_CAP_V * 0.96, W_CAP_H, 40)
        g.cubic_curve((3.4, 24.0), (3.4, 11.4), (7.4, 7.2), (13.2, 7.8), W_CAP_V * 0.96, W_CAP_H, 32)
    reg("6", "DIG_6", 17, 16, dig_6)

    def dig_7(g: GlyphCanvas):
        g.bar(2.8, 14.4, CAP_TOP + W_CAP_H * 0.55, W_CAP_H * 1.12, left_beak=2.6)
        g.cubic_curve((14.0, CAP_TOP + 0.8), (11.2, 16.0), (8.4, 23.4), (6.8, BASE), W_CAP_V, W_CAP_H * 1.1, 30)
    reg("7", "DIG_7", 17, 16, dig_7)

    def dig_8(g: GlyphCanvas):
        g.ellipse_arc(8.5, 12.6, 4.7, 4.9, 0, 360, W_CAP_V * 0.92, W_CAP_H, 36)
        g.ellipse_arc(8.5, 24.4, 5.5, 5.8, 0, 360, W_CAP_V, W_CAP_H, 40)
    reg("8", "DIG_8", 17, 16, dig_8)

    def dig_9(g: GlyphCanvas):
        g.ellipse_arc(8.4, 13.8, 5.2, 6.0, 0, 360, W_CAP_V * 0.96, W_CAP_H, 40)
        g.cubic_curve((13.6, 14.0), (13.6, 26.6), (9.6, 30.8), (3.8, 30.2), W_CAP_V * 0.96, W_CAP_H, 32)
    reg("9", "DIG_9", 17, 16, dig_9)

    # ==================== PUNCTUATION & SYMBOLS ====================
    reg(" ", "SPACE", 8, 8, lambda g: None)

    def p_dot(g: GlyphCanvas):
        g.circle(4.0, BASE - 1.5, 1.75)
    reg(".", "PERIOD", 8, 7, p_dot)

    def p_comma(g: GlyphCanvas):
        g.circle(4.4, BASE - 1.5, 1.7)
        g.cubic_curve((5.6, BASE - 1.4), (5.8, BASE + 2.4), (4.2, BASE + 4.4), (2.4, BASE + 5.0), 1.6, 1.2)
    reg(",", "COMMA", 8, 7, p_comma)

    def p_colon(g: GlyphCanvas):
        g.circle(4.0, 17.6, 1.7)
        g.circle(4.0, BASE - 1.5, 1.7)
    reg(":", "COLON", 8, 7, p_colon)

    def p_semi(g: GlyphCanvas):
        g.circle(4.4, 17.6, 1.7)
        p_comma(g)
    reg(";", "SEMICOLON", 8, 7, p_semi)

    def p_bullet(g: GlyphCanvas):
        # Crisp golden diamond-middot matching 01-Morning / 02-Evening separators!
        cx, cy, r = 5.0, 19.5, 2.3
        g.poly([(cx, cy - r), (cx + r, cy), (cx, cy + r), (cx - r, cy)])
    reg("•", "BULLET", 10, 10, p_bullet)

    def p_mdash(g: GlyphCanvas):
        g.bar(1.2, 18.8, 19.5, 1.8)
    reg("—", "EM_DASH", 20, 20, p_mdash)

    def p_ndash(g: GlyphCanvas):
        g.bar(1.4, 12.6, 19.5, 1.8)
    reg("–", "EN_DASH", 14, 14, p_ndash)

    def p_hyphen(g: GlyphCanvas):
        g.bar(1.6, 9.4, 20.0, 1.85)
    reg("-", "HYPHEN", 11, 11, p_hyphen)

    def p_minus(g: GlyphCanvas):
        g.bar(1.6, 11.4, 19.5, 1.85)
    reg("−", "MINUS", 13, 13, p_minus)

    def p_plus(g: GlyphCanvas):
        g.bar(1.8, 12.2, 19.5, 1.85)
        g.stem(7.0, 14.3, 24.7, 1.85, "none", "none")
    reg("+", "PLUS", 14, 14, p_plus)

    def p_times(g: GlyphCanvas):
        g.diag(2.8, 15.2, 11.2, 23.8, 1.8)
        g.diag(11.2, 15.2, 2.8, 23.8, 1.8)
    reg("×", "TIMES", 14, 14, p_times)

    def p_slash(g: GlyphCanvas):
        g.diag(10.6, CAP_TOP, 3.0, BASE + 1.5, 1.95)
    reg("/", "SLASH", 13, 13, p_slash)

    def p_excl(g: GlyphCanvas):
        g.poly([(3.4, CAP_TOP), (6.2, CAP_TOP), (5.5, 24.6), (4.1, 24.6)])
        g.circle(4.8, BASE - 1.5, 1.75)
    reg("!", "EXCLAM", 10, 9, p_excl)

    def p_quest(g: GlyphCanvas):
        g.ellipse_arc(7.6, 12.6, 4.6, 4.8, -165, 65, W_CAP_V * 0.92, W_CAP_H, 28)
        g.cubic_curve((10.4, 16.8), (7.6, 19.0), (7.4, 21.0), (7.4, 24.4), W_CAP_V * 0.85, W_CAP_H)
        g.circle(7.4, BASE - 1.5, 1.75)
    reg("?", "QUESTION", 15, 14, p_quest)

    def p_lparen(g: GlyphCanvas):
        g.cubic_curve((8.8, CAP_TOP - 0.5), (3.4, 13.5), (3.4, 26.5), (8.8, BASE + 3.5), W_CAP_V * 0.9, W_CAP_H)
    reg("(", "LPAREN", 11, 10, p_lparen)

    def p_rparen(g: GlyphCanvas):
        g.cubic_curve((2.2, CAP_TOP - 0.5), (7.6, 13.5), (7.6, 26.5), (2.2, BASE + 3.5), W_CAP_V * 0.9, W_CAP_H)
    reg(")", "RPAREN", 11, 10, p_rparen)

    def p_lguil(g: GlyphCanvas):
        for ox in (2.2, 7.6):
            g.diag(ox + 4.4, 16.4, ox, 22.0, 1.7)
            g.diag(ox, 22.0, ox + 4.4, 27.6, 1.7)
    reg("«", "LGUILLEMET", 15, 15, p_lguil)

    def p_rguil(g: GlyphCanvas):
        for ox in (2.4, 7.8):
            g.diag(ox, 16.4, ox + 4.4, 22.0, 1.7)
            g.diag(ox + 4.4, 22.0, ox, 27.6, 1.7)
    reg("»", "RGUILLEMET", 15, 15, p_rguil)

    def p_hash(g: GlyphCanvas):
        g.diag(7.2, CAP_TOP + 1.5, 5.0, BASE - 1.0, 1.85)
        g.diag(13.2, CAP_TOP + 1.5, 11.0, BASE - 1.0, 1.85)
        g.bar(2.2, 15.8, 15.5, 1.7)
        g.bar(1.6, 15.2, 23.0, 1.7)
    reg("#", "HASH", 17, 16, p_hash)

    def p_apos(g: GlyphCanvas):
        g.circle(3.8, CAP_TOP + 1.8, 1.35)
        g.cubic_curve((4.8, CAP_TOP + 1.8), (4.8, CAP_TOP + 4.8), (3.8, CAP_TOP + 6.4), (2.6, CAP_TOP + 7.2), 1.3, 1.0)
    reg("'", "APOS", 7, 7, p_apos)

    def p_quote(g: GlyphCanvas):
        for cx in (3.4, 8.2):
            g.circle(cx, CAP_TOP + 1.8, 1.3)
            g.poly([(cx - 0.8, CAP_TOP + 2.0), (cx + 0.8, CAP_TOP + 2.0), (cx + 0.2, CAP_TOP + 6.6), (cx - 0.5, CAP_TOP + 6.6)])
    reg('"', "QUOTE", 12, 11, p_quote)

    def p_pct(g: GlyphCanvas):
        g.ellipse_arc(5.4, 12.2, 2.8, 3.6, 0, 360, 1.65, 1.25, 24)
        g.ellipse_arc(14.6, 26.2, 2.8, 3.6, 0, 360, 1.65, 1.25, 24)
        g.diag(14.6, CAP_TOP + 0.8, 5.4, BASE - 0.4, 1.85)
    reg("%", "PERCENT", 20, 19, p_pct)

    def p_numero(g: GlyphCanvas):
        g.stem(3.6, CAP_TOP, BASE, W_CAP_V * 0.82, "left", "both", 0.72)
        g.stem(13.2, CAP_TOP, BASE, W_CAP_V * 0.82, "both", "none", 0.72)
        g.diag(4.0, CAP_TOP + 0.6, 12.8, BASE - 0.6, W_DIAG_THICK * 0.82)
        g.ellipse_arc(19.2, 13.0, 2.9, 3.6, 0, 360, 1.6, 1.2, 24)
        g.bar(16.2, 22.2, 19.6, 1.6)
    reg("№", "NUMERO", 24, 23, p_numero)

    return defs


# ---------------------------------------------------------------------------
# Kerning Pairs (optical spacing adjustments in design pixels)
# ---------------------------------------------------------------------------
KERNING_PAIRS = {
    # Latin display pairs (including PROJECT GENESIS!)
    ("P", "R"): -0.5,
    ("R", "O"): -0.8,
    ("O", "J"): -0.5,
    ("T", "A"): -2.2,
    ("A", "V"): -2.2,
    ("V", "A"): -2.2,
    ("A", "T"): -2.0,
    ("A", "W"): -1.6,
    ("W", "A"): -1.6,
    ("A", "Y"): -2.0,
    ("Y", "A"): -2.0,
    ("L", "T"): -2.0,
    ("L", "V"): -1.8,
    ("L", "Y"): -2.0,
    ("P", "A"): -1.8,
    ("F", "A"): -1.8,
    ("T", "o"): -1.6,
    ("T", "e"): -1.6,
    ("T", "a"): -1.6,
    ("V", "o"): -1.4,
    ("W", "o"): -1.2,
    ("G", "E"): -0.4,
    ("N", "E"): -0.2,
    ("S", "I"): -0.3,
    # Cyrillic uppercase & title-case pairs
    ("А", "Т"): -2.0,
    ("Т", "А"): -2.0,
    ("А", "У"): -1.8,
    ("У", "А"): -2.0,
    ("Г", "А"): -2.0,
    ("Г", "О"): -1.4,
    ("Г", "о"): -1.6,
    ("Г", "а"): -1.8,
    ("Г", "е"): -1.5,
    ("Г", "ё"): -1.5,
    ("Г", "д"): -1.4,
    ("Г", "л"): -1.6,
    ("Т", "о"): -1.8,
    ("Т", "а"): -1.8,
    ("Т", "е"): -1.6,
    ("Т", "ё"): -1.6,
    ("Т", "у"): -1.4,
    ("Т", "р"): -1.4,
    ("Т", "л"): -1.6,
    ("Р", "А"): -1.8,
    ("Р", "а"): -1.4,
    ("Р", "о"): -1.0,
    ("Р", "е"): -1.0,
    ("У", "а"): -1.6,
    ("У", "о"): -1.4,
    ("У", "е"): -1.4,
    ("А", "Л"): -1.2,
    ("Л", "А"): -0.8,
    ("О", "А"): -1.0,
    ("А", "О"): -1.0,
    ("Д", "А"): -1.0,
    ("Д", "О"): -0.6,
    ("Ж", "А"): -0.8,
    ("К", "О"): -1.0,
    ("К", "о"): -1.0,
    ("К", "а"): -0.8,
    ("В", "А"): -1.0,
    ("С", "в"): -0.4,
    ("Б", "у"): -0.6,
    ("г", "о"): -1.2,
    ("г", "а"): -1.2,
    ("г", "е"): -1.0,
    ("т", "о"): -1.2,
    ("т", "а"): -1.2,
    ("т", "е"): -1.0,
    ("р", "а"): -0.8,
    ("у", "а"): -0.8,
    ("«", "А"): -1.0,
    ("А", "»"): -1.0,
    ("«", "З"): -0.6,
}


# ---------------------------------------------------------------------------
# Stepped Voxel Golden Sunrise Emblem (48 x 28 voxel grid)
# ---------------------------------------------------------------------------
# Legend:
#   '.' transparent
#   'S' deep dark-teal drop-shadow / outline (#08171C)
#   'B' dark antique bronze edge (#9A6C22)
#   'G' rich sunlit gold (#DFAC46)
#   'H' bright cream-gold highlight (#FFF0A8)
#   'R' subtle warm amber horizon line (#C99538)

def build_sunrise_emblem_grid():
    W, H = 48, 28
    grid = [["." for _ in range(W)] for _ in range(H)]

    def put(x, y, ch):
        if 0 <= x < W and 0 <= y < H:
            grid[y][x] = ch

    cx = 23.5
    horizon_y = 21

    # 1. Stepped semicircular golden sunrise disc (strictly bilaterally symmetric!)
    for y in range(11, horizon_y):
        for x in range(13, 24):
            dx = (x + 0.5) - cx
            dy = (horizon_y - 0.1) - (y + 0.5)
            d = math.hypot(dx, dy)
            if d <= 9.2:
                if d <= 4.8 and y >= 15:
                    ch = "H"
                elif d <= 7.4:
                    ch = "G"
                else:
                    ch = "B"
                put(x, y, ch)
                put(W - 1 - x, y, ch)

    # Smooth luminous highlight dome inside disc (symmetric)
    for x in range(21, 27):
        put(x, 14, "H")
    for x in range(19, 29):
        put(x, 15, "H")
    for x in range(18, 30):
        put(x, 16, "H")
    for x in range(17, 31):
        put(x, 17, "H")
        put(x, 18, "H")
        put(x, 19, "H")
        put(x, 20, "H")

    # 2. Radiating stepped voxel rays (strictly mirrored left/right, clean stepped staircases)
    # Center tall stepped spire (2 voxels wide)
    for y in range(1, 10):
        ch = "H" if y >= 5 else ("G" if y >= 3 else "B")
        put(23, y, ch)
        put(24, y, ch)

    # Symmetric paired rays defined on the RIGHT half, mirrored cleanly to the LEFT half!
    right_rays = [
        # Inner-upper diagonal ray (~24 deg)
        [(27, 10, "H"), (27, 9, "H"), (28, 9, "H"), (28, 8, "G"), (28, 7, "G"), (29, 6, "G"), (29, 5, "B"), (29, 4, "B")],
        # Main 45-degree stepped diagonal ray
        [(31, 13, "H"), (32, 13, "H"), (32, 12, "H"), (33, 12, "G"), (33, 11, "G"), (34, 11, "G"), (34, 10, "G"), (35, 10, "B"), (35, 9, "B"), (36, 8, "B")],
        # Lower side ray (~68 deg, clean outward stepped staircase without hook)
        [(34, 17, "H"), (35, 17, "H"), (36, 17, "G"), (37, 16, "G"), (38, 16, "G"), (39, 16, "B"), (40, 15, "B")],
        # Crisp 1-voxel sparkle accents between rays
        [(26, 7, "H"), (31, 9, "H"), (35, 14, "H")],
    ]
    for ray in right_rays:
        for rx, ry, ch in ray:
            put(rx, ry, ch)
            put(W - 1 - rx, ry, ch)

    # 3. Primary horizon bar + subtle stepped secondary reflection line below
    for x in range(3, 45):
        ch = "H" if 17 <= x <= 30 else ("G" if 9 <= x <= 38 else "R")
        put(x, horizon_y, ch)
    for x in range(6, 42):
        put(x, horizon_y + 1, "B")
    # Secondary lower horizon ripple (classic stepped brass reflection)
    for x in range(11, 37):
        ch = "G" if 18 <= x <= 29 else "R"
        put(x, horizon_y + 3, ch)
    for x in range(18, 30):
        put(x, horizon_y + 5, "B")

    return ["".join(row) for row in grid]


EMBLEM_PALETTE = {
    "H": "#FFF0A8",
    "G": "#E5B44A",
    "R": "#C89336",
    "B": "#946824",
    "S": "#08171C",
}


def write_sunrise_svg(path: Path, grid_rows):
    h = len(grid_rows)
    w = len(grid_rows[0])
    scale = 10
    lines = [
        '<?xml version="1.0" encoding="UTF-8"?>',
        f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {w * scale} {h * scale}" width="{w * scale}" height="{h * scale}" shape-rendering="crispEdges">',
        "  <title>PROJECT GENESIS — Stepped Golden Sunrise Emblem</title>",
        "  <desc>Original procedural stepped voxel golden sunrise disc with radiating stepped rays and horizon bars.</desc>",
        '  <g id="emblem-shadow" opacity="0.55">',
    ]
    for y, row in enumerate(grid_rows):
        for x, ch in enumerate(row):
            if ch != ".":
                lines.append(
                    f'    <rect x="{x * scale + 2}" y="{y * scale + 3}" width="{scale}" height="{scale}" fill="{EMBLEM_PALETTE["S"]}"/>'
                )
    lines.append("  </g>")
    lines.append('  <g id="sunrise-voxels">')
    for y, row in enumerate(grid_rows):
        for x, ch in enumerate(row):
            if ch in EMBLEM_PALETTE:
                lines.append(
                    f'    <rect x="{x * scale}" y="{y * scale}" width="{scale}" height="{scale}" fill="{EMBLEM_PALETTE[ch]}"/>'
                )
    lines.append("  </g>")
    lines.append("</svg>")
    path.write_text("\n".join(lines) + "\n", encoding="utf-8")


# ---------------------------------------------------------------------------
# Reference Showcase Renderers (for visual inspection outside Assets/)
# ---------------------------------------------------------------------------

def render_text_rgba(text: str, glyph_map: dict, tracking: float = 1.0, scale: float = 1.0,
                     top_color=(255, 244, 206), bot_color=(224, 174, 78), shadow=True):
    """Renders text using our exact GlyphTable + Kerning data into an RGBA PIL Image."""
    adv_total = 0.0
    for idx, ch in enumerate(text):
        g = glyph_map.get(ch) or glyph_map.get(" ")
        if idx > 0:
            adv_total += KERNING_PAIRS.get((text[idx - 1], ch), 0.0) + tracking
        adv_total += g["advance"]
    pad = 8
    w = max(1, int(math.ceil(adv_total + pad * 2)))
    h = CELL_H + pad * 2
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    px = img.load()

    def blit(g, ox, oy, use_shadow):
        rows = g["rows"]
        gw = g["width"]
        ix0 = int(math.floor(ox + 0.5))
        iy0 = int(math.floor(oy + 0.5))
        for y in range(CELL_H):
            t = max(0.0, min(1.0, (y - CAP_TOP) / (BASE - CAP_TOP)))
            r = int(top_color[0] * (1 - t) + bot_color[0] * t)
            gr = int(top_color[1] * (1 - t) + bot_color[1] * t)
            b = int(top_color[2] * (1 - t) + bot_color[2] * t)
            row = rows[y]
            dy = iy0 + y
            if dy < 0 or dy >= h:
                continue
            for x in range(gw):
                a16 = int(row[x], 16)
                if a16 == 0:
                    continue
                alpha = int(a16 * 17)
                dx = ix0 + x
                if 0 <= dx < w:
                    if use_shadow:
                        sr, sg, sb, sa = px[dx, dy]
                        na = min(255, int(alpha * 0.78))
                        if na > sa:
                            px[dx, dy] = (6, 18, 22, na)
                    else:
                        dr, dg, db, da = px[dx, dy]
                        af = alpha / 255.0
                        out_a = af + (da / 255.0) * (1.0 - af)
                        if out_a > 1e-4:
                            or_ = (r * af + dr * (da / 255.0) * (1.0 - af)) / out_a
                            og_ = (gr * af + dg * (da / 255.0) * (1.0 - af)) / out_a
                            ob_ = (b * af + db * (da / 255.0) * (1.0 - af)) / out_a
                            px[dx, dy] = (int(or_), int(og_), int(ob_), int(out_a * 255))

    if shadow:
        cursor = float(pad)
        for idx, ch in enumerate(text):
            g = glyph_map.get(ch) or glyph_map.get(" ")
            if idx > 0:
                cursor += KERNING_PAIRS.get((text[idx - 1], ch), 0.0) + tracking
            blit(g, cursor + 1.5, pad + 2.0, True)
            cursor += g["advance"]

    cursor = float(pad)
    for idx, ch in enumerate(text):
        g = glyph_map.get(ch) or glyph_map.get(" ")
        if idx > 0:
            cursor += KERNING_PAIRS.get((text[idx - 1], ch), 0.0) + tracking
        blit(g, cursor, pad, False)
        cursor += g["advance"]

    if abs(scale - 1.0) > 1e-3:
        nw = max(1, int(round(w * scale)))
        nh = max(1, int(round(h * scale)))
        img = img.resize((nw, nh), Image.Resampling.LANCZOS)
    return img


def render_emblem_rgba(grid_rows, pixel_size=8, shadow=True):
    h = len(grid_rows)
    w = len(grid_rows[0])
    pad = pixel_size
    img = Image.new("RGBA", (w * pixel_size + pad * 2, h * pixel_size + pad * 2), (0, 0, 0, 0))
    draw = ImageDraw.Draw(img)

    def hex_rgba(hx, a=255):
        return (int(hx[1:3], 16), int(hx[3:5], 16), int(hx[5:7], 16), a)

    if shadow:
        sh = hex_rgba(EMBLEM_PALETTE["S"], 175)
        for y, row in enumerate(grid_rows):
            for x, ch in enumerate(row):
                if ch != ".":
                    x0 = pad + x * pixel_size + max(2, pixel_size // 3)
                    y0 = pad + y * pixel_size + max(2, pixel_size // 2)
                    draw.rectangle([x0, y0, x0 + pixel_size - 1, y0 + pixel_size - 1], fill=sh)
    for y, row in enumerate(grid_rows):
        for x, ch in enumerate(row):
            if ch in EMBLEM_PALETTE:
                x0 = pad + x * pixel_size
                y0 = pad + y * pixel_size
                draw.rectangle([x0, y0, x0 + pixel_size - 1, y0 + pixel_size - 1], fill=hex_rgba(EMBLEM_PALETTE[ch]))
    return img


def draw_brass_panel(img: Image.Image, box, fill=(12, 31, 37, 255)):
    draw = ImageDraw.Draw(img)
    x0, y0, x1, y1 = box
    draw.rectangle([x0, y0, x1, y1], fill=fill)
    # Outer brass + inner hairline + stepped corner accents
    outer = (216, 173, 86, 255)
    inner = (130, 102, 52, 220)
    draw.rectangle([x0, y0, x1, y1], outline=outer, width=2)
    draw.rectangle([x0 + 5, y0 + 5, x1 - 5, y1 - 5], outline=inner, width=1)
    for cx, cy in ((x0, y0), (x1 - 8, y0), (x0, y1 - 8), (x1 - 8, y1 - 8)):
        draw.rectangle([cx, cy, cx + 8, cy + 8], outline=outer, width=2)


def export_reference_sheets(out_dir: Path, glyph_map: dict, emblem_rows):
    out_dir.mkdir(parents=True, exist_ok=True)

    # 1. 10-Sunrise-Emblem.png (Emblem showcase in multiple sizes & contexts)
    sheet1 = Image.new("RGBA", (1400, 820), (8, 22, 27, 255))
    draw_brass_panel(sheet1, (24, 24, 1376, 796), (12, 31, 37, 255))
    hdr = render_text_rgba("ЗНАК ВОСХОДА • PROJECT GENESIS", glyph_map, tracking=2.0, scale=1.2)
    sheet1.alpha_composite(hdr, ((1400 - hdr.width) // 2, 52))
    big = render_emblem_rgba(emblem_rows, pixel_size=14)
    sheet1.alpha_composite(big, (140, 150))
    # Light parchment preview box on right
    draw_brass_panel(sheet1, (860, 165, 1310, 440), (242, 233, 208, 255))
    med = render_emblem_rgba(emblem_rows, pixel_size=7, shadow=True)
    sheet1.alpha_composite(med, (860 + (450 - med.width) // 2, 195))
    # Small HUD crest sizes at bottom right (cleanly framed inside each brass box)
    box_x = 860
    for psz, bw in ((3, 174), (2, 126), (1, 86)):
        sm = render_emblem_rgba(emblem_rows, pixel_size=psz, shadow=True)
        draw_brass_panel(sheet1, (box_x, 475, box_x + bw, 595), (14, 37, 44, 255))
        sheet1.alpha_composite(sm, (box_x + (bw - sm.width) // 2, 475 + (120 - sm.height) // 2))
        box_x += bw + 18
    sub = render_text_rgba("СТУПЕНЧАТЫЙ ЗОЛОТОЙ ДИСК И ЛИНИИ ГОРИЗОНТА • 48×28 ВОКСЕЛЕЙ", glyph_map, tracking=1.0, scale=0.82,
                           top_color=(188, 212, 208), bot_color=(142, 174, 170))
    sheet1.alpha_composite(sub, ((1400 - sub.width) // 2, 710))
    sheet1.save(out_dir / "10-Sunrise-Emblem.png")

    # 2. 10-Wordmark-Genesis.png (Hero Lockup matching 01-Morning / 02-Evening)
    sheet2 = Image.new("RGBA", (1600, 900), (8, 22, 27, 255))
    draw_brass_panel(sheet2, (28, 28, 1572, 872), (12, 31, 37, 255))
    emb = render_emblem_rgba(emblem_rows, pixel_size=7)
    sheet2.alpha_composite(emb, ((1600 - emb.width) // 2, 88))
    proj = render_text_rgba("P R O J E C T", glyph_map, tracking=4.0, scale=1.3,
                            top_color=(244, 233, 200), bot_color=(212, 180, 112))
    sheet2.alpha_composite(proj, ((1600 - proj.width) // 2, 305))
    gen = render_text_rgba("G E N E S I S", glyph_map, tracking=6.5, scale=2.75,
                           top_color=(255, 248, 218), bot_color=(224, 172, 74))
    sheet2.alpha_composite(gen, ((1600 - gen.width) // 2, 375))
    draw2 = ImageDraw.Draw(sheet2)
    draw2.line([(360, 565), (560, 565)], fill=(216, 173, 86, 220), width=2)
    draw2.line([(1040, 565), (1240, 565)], fill=(216, 173, 86, 220), width=2)
    town = render_text_rgba("Светлая Бухта", glyph_map, tracking=2.0, scale=1.45,
                            top_color=(247, 240, 220), bot_color=(228, 214, 178))
    sheet2.alpha_composite(town, ((1600 - town.width) // 2, 526))
    ed = render_text_rgba("РОД И ВРЕМЕНА ГОДА • ПОЛЕВАЯ ЛЕТОПИСЬ", glyph_map, tracking=1.6, scale=1.05,
                          top_color=(165, 208, 194), bot_color=(122, 168, 158))
    sheet2.alpha_composite(ed, ((1600 - ed.width) // 2, 660))
    ru_samp = render_text_rgba("Ина Бьёрк «Золотой колос» • Год 124 • Лето • 07:40", glyph_map, tracking=1.2, scale=0.95,
                               top_color=(247, 240, 220), bot_color=(214, 190, 134))
    sheet2.alpha_composite(ru_samp, ((1600 - ru_samp.width) // 2, 750))
    sheet2.save(out_dir / "10-Wordmark-Genesis.png")

    # 3. 10-Cyrillic-Glyph-Sheet.png (Complete Cyrillic/Latin/Digit/Punctuation Audit Sheet)
    sheet3 = Image.new("RGBA", (2048, 1420), (8, 22, 27, 255))
    draw_brass_panel(sheet3, (24, 24, 2024, 1396), (12, 31, 37, 255))
    lines = [
        ("АКЦЕНТНЫЙ КИРИЛЛИЧЕСКИЙ ШРИФТ • GENESIS DISPLAY SERIF", 1.25, (255, 242, 195), (218, 168, 74)),
        ("КЛЮЧЕВЫЕ ГЛИФЫ:   Ё ё   Й й   Д д   Ж ж   Л л   Ц ц   Щ щ", 1.45, (255, 248, 220), (235, 192, 92)),
        ("А Б В Г Д Е Ё Ж З И Й К Л М Н О П", 1.35, (247, 240, 220), (222, 204, 162)),
        ("Р С Т У Ф Х Ц Ч Ш Щ Ъ Ы Ь Э Ю Я", 1.35, (247, 240, 220), (222, 204, 162)),
        ("а б в г д е ё ж з и й к л м н о п р", 1.35, (247, 240, 220), (214, 202, 174)),
        ("с т у ф х ц ч ш щ ъ ы ь э ю я", 1.35, (247, 240, 220), (214, 202, 174)),
        ("A B C D E F G H I J K L M N O P Q R S T U V W X Y Z", 1.12, (214, 226, 222), (170, 194, 190)),
        ("a b c d e f g h i j k l m n o p q r s t u v w x y z", 1.12, (214, 226, 222), (170, 194, 190)),
        ("0 1 2 3 4 5 6 7 8 9   •   07:40   •   18:20   •   1234567890", 1.25, (255, 232, 162), (220, 174, 80)),
        ("«» — – • . , : ; / ! ? ( ) + - − × # ' \" % №", 1.25, (247, 240, 220), (206, 184, 130)),
        ("Съешь ещё этих мягких французских булок, да выпей чаю!", 1.12, (247, 240, 220), (224, 212, 184)),
        ("Мастерица Всеслава Добромилова «Хранительница Золотого Колоса»", 1.05, (166, 216, 196), (124, 176, 164)),
        ("Земледелец • Каменотёс • Лесоруб • Строитель • Пастух • Щипач", 1.05, (247, 240, 220), (212, 196, 158)),
    ]
    y = 58
    for text, sc, c0, c1 in lines:
        im = render_text_rgba(text, glyph_map, tracking=1.4, scale=sc, top_color=c0, bot_color=c1)
        if im.width > 1940:
            ratio = 1940.0 / im.width
            im = im.resize((1940, max(1, int(im.height * ratio))), Image.Resampling.LANCZOS)
        sheet3.alpha_composite(im, (64, y))
        y += im.height + 24
    sheet3.save(out_dir / "10-Cyrillic-Glyph-Sheet.png")


def main():
    parser = argparse.ArgumentParser(description="Build PROJECT GENESIS 0.3.0 branding and font assets.")
    parser.add_argument(
        "--out-dir",
        default=str(Path(__file__).resolve().parent),
        help="Output folder for SVG, GlyphTable.txt, Kerning.txt, AccentFontSpec.json",
    )
    parser.add_argument(
        "--export-refs",
        default="",
        help="Optional output directory (outside Assets/) for high-res PNG showcase sheets",
    )
    args = parser.parse_args()
    out_dir = Path(args.out_dir)
    out_dir.mkdir(parents=True, exist_ok=True)

    emblem_rows = build_sunrise_emblem_grid()
    write_sunrise_svg(out_dir / "SunriseEmblem.svg", emblem_rows)

    defs = build_glyph_definitions()
    glyph_map = {}
    glyph_table_lines = [
        "# PROJECT GENESIS 0.3.0 — Genesis Display Serif Glyph Table",
        f"# VERSION 1 CELL_HEIGHT {CELL_H} CAP_TOP {int(CAP_TOP)} BASELINE {int(BASE)} X_TOP {int(X_TOP)}",
        "# Format: GLYPH <hex_codepoint> <glyph_id> <width> <advance> followed by CELL_HEIGHT rows of hex nibbles (0-F)",
    ]
    spec_glyphs = []

    seen_cp = set()
    for ch, gid, width, advance, draw_fn in defs:
        cp = ord(ch)
        assert cp not in seen_cp, f"Duplicate codepoint U+{cp:04X}"
        seen_cp.add(cp)
        canvas = GlyphCanvas(width, CELL_H)
        draw_fn(canvas)
        rows = canvas.render_hex_rows()
        ink_pixels = sum(1 for r in rows for c in r if c != "0")
        if ch != " ":
            assert ink_pixels > 0, f"Empty glyph for {ch} ({gid})"
        glyph_map[ch] = {
            "char": ch,
            "codepoint": f"U+{cp:04X}",
            "id": gid,
            "width": width,
            "advance": advance,
            "ink_pixels": ink_pixels,
            "rows": rows,
        }
        glyph_table_lines.append(f"GLYPH {cp:04X} {gid} {width} {advance}")
        glyph_table_lines.extend(rows)
        spec_glyphs.append(
            {
                "char": ch,
                "codepoint": f"U+{cp:04X}",
                "id": gid,
                "width": width,
                "advance": advance,
                "ink_pixels": ink_pixels,
            }
        )

    (out_dir / "GlyphTable.txt").write_text("\n".join(glyph_table_lines) + "\n", encoding="utf-8")

    kern_lines = [
        "# PROJECT GENESIS 0.3.0 — Genesis Display Serif Kerning Table",
        "# Format: KERN <left_hex> <right_hex> <delta_px>  # <pair>",
    ]
    spec_kerning = []
    for (a, b), delta in sorted(KERNING_PAIRS.items(), key=lambda kv: (ord(kv[0][0]), ord(kv[0][1]))):
        kern_lines.append(f"KERN {ord(a):04X} {ord(b):04X} {delta:.2f}  # {a}{b}")
        spec_kerning.append({"left": a, "right": b, "left_cp": f"U+{ord(a):04X}", "right_cp": f"U+{ord(b):04X}", "delta": delta})
    (out_dir / "Kerning.txt").write_text("\n".join(kern_lines) + "\n", encoding="utf-8")

    spec = {
        "name": "Genesis Display Serif",
        "version": "0.3.0",
        "origin": "100% original procedural vector + wedge-serif generator (BuildBrandingAssets.py)",
        "latin_for_cyrillic_substitution": False,
        "metrics": {
            "cell_height": CELL_H,
            "cap_top": CAP_TOP,
            "x_top": X_TOP,
            "baseline": BASE,
            "descender": DESC,
            "cap_height": BASE - CAP_TOP,
            "x_height": BASE - X_TOP,
            "tabular_digit_advance": 16,
        },
        "sunrise_emblem": {
            "width": len(emblem_rows[0]),
            "height": len(emblem_rows),
            "palette": EMBLEM_PALETTE,
            "grid": emblem_rows,
        },
        "glyph_count": len(spec_glyphs),
        "kerning_count": len(spec_kerning),
        "glyphs": spec_glyphs,
        "kerning": spec_kerning,
    }
    (out_dir / "AccentFontSpec.json").write_text(json.dumps(spec, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")

    if args.export_refs:
        export_reference_sheets(Path(args.export_refs), glyph_map, emblem_rows)

    print(
        f"Built Genesis branding assets: {len(spec_glyphs)} glyphs, {len(spec_kerning)} kerning pairs, "
        f"{len(emblem_rows[0])}x{len(emblem_rows)} sunrise emblem -> {out_dir}"
    )


if __name__ == "__main__":
    main()
