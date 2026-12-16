# 真素材落位说明（M1 阶段：02 旧木纹与 03 半透皮革纹理已落位，其余缺失回落程序占位）

本目录按蓝图 8.4 归档约定预留运行时素材。**目前 02 旧木纹（`tex_wood_dark`）与 03 半透皮革纹理
（`tex_leather_translucent`）已落位**，其余槽位仍缺失——缺失部分使用 `src/art/placeholder/` 的程序化占位
（平涂 + 几何剪影 + 真实镂空），并在画面内明确标注“程序占位 · 待替换 09 / 13 / 14”。

Vite 会把 `public/` 原样复制到 `dist/`，路径相对站点根（`vite.config.ts` 用 `base: './'`）。

## 一、运行时素材落位表（按蓝图 8.4 命名）

| 槽位 id | 放入文件（相对 `public/`） | 蓝图编号 | 建议规格 | 当前状态 / 缺失时回落 |
|---|---|---|---|---|
| `tex_wood_dark` | `assets/gen/textures/tex_wood_dark.webp` | 02 旧木纹无缝贴图 | 1024×1024 可四面平铺 WebP ≤220KB；母版 2048×2048 PNG 无损 | **已落位 v01**（母版 `art-source/gen/02_tex_wood_dark_v01.png`、记录 `art-source/gen/02_tex_wood_dark.json`）；舞台木梁/边梃/下槛/木案、木牌/按钮/签条/点灯屏的平涂/渐变木色占位已被真实木纹替换（映亮木纹带用保色相明度调制木纹：只按木纹明暗调琥珀底 ±约 10% 亮度），接入见第四节 |
| `tex_leather_translucent` | `assets/gen/textures/tex_leather_translucent.webp`（轻量版 `tex_leather_light.webp`） | 03 半透皮革纹理 | 1024×1024 可四面平铺 WebP ≤240KB；轻量 512×512 ≤96KB | **已落位 v01**（副本见 `art-source/gen/03_tex_leather_translucent_v01.png` 与同名 `.json` 记录）；无叠加（亮子用程序纸纤维、影人用平涂色块）的占位表现已被替换，接入见第三节 |
| `bg_ch3_carving` | `assets/gen/bg/bg_ch3_carving.webp` | 09 第三章背景 | 影窗 1080×1320（设计稿 9:11 2160×2640），≤260KB | `backdropArt.ts` + 亮子（径向暖光 + 纸纤维） |
| `puppet_xundeng_plain` | `assets/gen/puppet/xundeng_plain_full.webp` | 13 巡灯·素坯 | 透明底 WebP，人物高 ≥900px，≤140KB | `puppetArt.ts`（几何剪影 + 镂空骨架） |
| `puppet_xundeng_colored` | `assets/gen/puppet/xundeng_colored_full.webp` | 14 巡灯·成品 | 透明底 WebP，与 13 同轮廓，≤160KB | `puppetArt.ts` 染色分层版 |
| `prop_ch2_pattern_lineart` | `assets/gen/props/ch2_pattern_lineart.png` | 19 样谱（墨线谱） | 1024×1280 透明底 PNG，≤180KB | 引导折线代码生成墨线 |
| `collect_knife` | `assets/gen/relics/collect_knife.webp` | 遗影卡·卷口刻刀 | 3:4，≤60KB | M1 未实现遗影卡（M2） |

槽位定义在 `src/data/assets.ts`；放进去即自动采用，`window.__xunyi.state().assets` 会从
`placeholder` 变为 `asset`。

> **替换后必做（蓝图 8.4 六色板红线）**：真素材会改变整屏占比（尤其 09 背景与 13 素坯的
> 布景取舍），请重新跑 `npm run build && npm run e2e && npm run check:palette`；
> 若不达标需回到美术校色或调整布景层，不得直接上线。
> 另：素坯 13 的底图在 `HideRaster` 中只替换“皮面底图”，刀路墨线、铜圈标记、镂空空隙
> 仍由代码叠加；若 13 的轮廓位置与 `src/gameplay/ch3_pattern.ts` 不一致，需要按 13 重标引导线坐标。

## 二、音频落位（蓝图 7.3 ID 不变）

真音频放入 `public/assets/audio/sfx/{id}.mp3`，并把 `src/data/audio.ts` 的
`AUDIO_ASSETS_READY` 改为 `true`。已占位的 ID：

| 音频 ID | 触发 | 说明 |
|---|---|---|
| `knife_cut_loop` | 走刀（循环） | **招牌手感音**；速度越快越亮越密，停顿即停、降调 |
| `leather_curl` | 切透起屑 | 薄皮卷曲轻响 |
| `cut_seam_chime` | 刀顿“切透”档 | 极轻瓷碗泛音（气声多、金属少） |
| `slip_mistake` | 毛边/裂口/断筋 | 低音硬弦闷响 + 皮面轻颤，不刺耳 |
| `patch_press` | 补皮按住 0.5s 落定 | 刷胶轻黏 + 压平皮面“嗒” |
| `lamp_light` | 点灯屏点击 | 火苗燃起 + 灯油轻爆 |
| `ui_wood_tap` | 木牌/按钮 | 木扣轻响 |
| `ui_paper_slide` | 签条滑入 | 粗纸摩擦 |
| `ui_stamp` | 灯印落纸 | 软木印 + 印泥闷响 |
| `stamp_fine` | 细工印落纸 | 金石轻扣 + 清亮泛音 |

放入文件并打开开关后，`AudioEngine` 优先播放解码后的文件，单个缺失自动回落程序合成（不会静音）。
当前 10 个音效均为 Web Audio 实时合成占位（见 `src/audio/AudioEngine.ts`），不是成品音质。

## 三、03 半透皮革纹理（`tex_leather_translucent`，已在 M1 落位）

| 项 | 路径 | 规格 |
|---|---|---|
| 母版（无损） | `art-source/gen/03_tex_leather_translucent_v01.png` | 2048×2048 PNG，逐像素落在 `#C9822B`→`#E9D8A6` 色段 t∈[0.312, 0.808]，均值 t≈0.600（`#DCB675` / `#DDB675`） |
| 运行时 | `web/public/assets/gen/textures/tex_leather_translucent.webp` | 1024×1024 WebP，≤240KB，四面可平铺 |
| 轻量（CSS 叠加） | `web/public/assets/gen/textures/tex_leather_light.webp` | 512×512 WebP |
| 参数与校验记录 | `art-source/gen/03_tex_leather_translucent.json` | 源图/水印修补/平铺/配色/实测/体积 |
| 证据与报告 | `web/docs/evidence/24–31_leather_*`、`web/docs/evidence/03-leather-texture-report.md` | 水印前后、2×2 平铺与接缝特写、限色实测、M4 顾问原文与取舍 |

**可复用材质能力（不绑定界面逻辑，M2 直接调用）**：

- `src/art/materials/leatherMaterial.ts`
  - `LEATHER_MATERIAL` / `LEATHER_SURFACES`：色段两端 `amber #C9822B`、`paper #E9D8A6`；表面预设
    `backlight`（亮子/迎光看皮，不透明度 0.09、tile 512）、`hide`（影人/皮料半透皮，0.20、tile 384）、
    `slip`（UI 纸签，0.11、tile 320）、`remnant`（残留皮料装饰，0.42、tile 448）；文字避让常量 `textSafe`
    （轮廓/文字 7px 内 ×0.6、文字笔画内 ≤0.04，M4 口径）。
  - `paintLeatherOverlay(ctx, x, y, w, h, { surface, opacity, tint, tintAlpha, blend, tile, offsetX, offsetY, image })`：
    Canvas 2D 叠加（缺图返回 `false`，等同无叠加）；`blend:'source-atop'` 只叠已绘皮面、不污染镂空孔；
    `tint` 在底图上正片叠底做运行时染色（朱砂/靛青/石绿）。
  - `leatherTileCanvas(opts)`：可循环 tile 画布（带缓存），需要 TilingSprite 时直接用。
  - `setLeatherTexture(img)` / `initLeatherTheme()`（写 `:root --leather-tex`）/ `applyLeatherCss(el, surface)`。
- `src/styles/leather.css` + `src/styles/tokens.css`：DOM 用法 `<div class="leather-surface leather-slip">…</div>`
  （`leather-backlight` / `leather-hide` / `leather-slip` / `leather-remnant`），`::before` 以 `multiply` 叠加
  `--leather-tex`，强度/平铺尺寸取 `--leather-opacity-*` / `--leather-tile`。
- 接入点：`App.ts` 在 `resolveAssets()` 后 `setLeatherTexture(this.assets.leather)`；`stageArt.ts`
  `createBacklightCanvas({ leather })` 画亮子底纹；`puppetArt.ts` `paintHideBase(..., leather)` 与
  `HideRaster`（asset 路径 0.16 / 补丁 0.12）给影人皮面加纤维；`window.__xunyi.state().assets.using.leather`
  暴露 `asset | placeholder`。

**红线**：叠加一律用正片叠底/`source-atop` 且保持低不透明度（亮子 9%、影人 20%、纸签 11%、补丁 12%），
不得把底图直接当作大面积主色平铺（底图均值在琥珀—暖白中段，直接大面积平铺会拉偏六色板占比）。

## 四、02 旧木纹纹理（`tex_wood_dark`，已落位）

| 项 | 路径 | 规格 |
|---|---|---|
| 母版（无损） | `art-source/gen/02_tex_wood_dark_v01.png` | 2048×2048 PNG RGB8，中位色 `#2C2017`，亮度 P5/P50/P95 ≈ 20/34/51 |
| 运行时 | `web/public/assets/gen/textures/tex_wood_dark.webp` | 1024×1024 WebP（q=87，210,798 B ≤ 220,000 B 预算），四面可平铺 |
| 记录 | `art-source/gen/02_tex_wood_dark.json` | 源图/水印修补/平铺/校色/实测校验（含运行时边缘对掺参数） |
| 证据与报告 | `web/docs/evidence/02-wood-*`、`web/docs/evidence/wood-texture-report.json`、`web/docs/evidence/02-wood-texture-report.md` | 水印前后对比、2×2 平铺与接缝放大、限色实测、体积、M4 咨询记录与取舍 |

**可复用材质能力（不绑定界面逻辑，M2 直接调用）**：

- `src/art/materials/woodMaterial.ts`
  - `WOOD_MATERIAL`：`runtimePath`、`size: 1024`、`budgetBytes: 220000`、`medianHex: '#2C2017'`、
    `frameDark: '#1B1410'`、`smokeBrown: '#3A2A1E'`。
  - `WOOD_SURFACES` 表面预设：`beam`（灯箱上梁/顶部木梁，横纹，tile 512）、`stile`（左右边梃，竖纹旋转 90°，tile 384）、
    `sill`（下槛，tile 384）、`desk`（底部木案/工具槽，tile 512）、`litDesk`（映亮木纹带：琥珀底 + 保色相明度调制木纹，toneStrength 0.22，tile 384）、
    `frame`（主菜单/章节页木框，M2 预留，tile 512）、`plaque`（弹窗木牌，tile 512）、`button`（木牌按钮/暂停键/工具栏底板，tile 384）、
    `sign`（字幕签条，tile 320）。
  - `paintWoodFill(ctx, x, y, w, h, { surface, tile, grain, opacity, offsetX, offsetY, image })`：
    Canvas 2D 铺贴（缺图返回 `false`，保留调用方已画的平涂/渐变底）；`grain:'v'` 生成旋转 90° 的竖向木纹 tile。
  - `woodTileCanvas(opts)`：可循环 tile 画布（带缓存），需要 TilingSprite 时直接用。
  - `setWoodTexture(img)` / `initWoodTheme()`（写 `:root --mat-wood-image`）/ `applyWoodCss(el, surface)` / `woodCssVars(surface)`。
- `src/styles/wood-material.css` + `src/styles/tokens.css`：DOM 用法 `<div class="mat-wood mat-wood--frame|--plaque|--btn|--sign">…</div>`，
  纹理层叠在原有渐变底色之上（`--mat-wood-image` 为 `none` 时自动回落）；`--mat-wood-tile-frame/plaque/btn/sign` 控制平铺尺寸。
  现有界面 `.plaque` / `.wood-btn` / `.tool-plate` / `.hud-pause` / `.sign` / `.boot-screen` 与 `#letterbox` 已直接叠上木纹层。
- 接入点：`App.ts` 在 `resolveAssets()` 后 `setWoodTexture(this.assets.wood)` 并传入 `Ch3Scene.create({ wood })`；
  `stageArt.ts` 的 `createStageBackgroundCanvas({ wood })` 替换顶部木梁（112–220）与底部木案（1580–1798）平涂，
  映亮带（1798–1920）用 `paintWoodOnTone` 保色相明度调制（不改色相，整带仍归牛皮琥珀）；`drawFrameOverlay(ctx, { wood })` 替换上梁/边梃（竖纹）/下槛平涂（阴刻线与铜包角不变）；
  `window.__xunyi.state().assets.using.wood` 暴露 `asset | placeholder`。

**红线**：木纹底色 100% 归入褐黑锚点，只能铺在原本就是褐黑/木色的区域（木框、木案、木牌、按钮、签条）；
映亮木纹带（最近色=牛皮琥珀）不得被暗木纹直接叠色覆盖（实测 10% 正片叠底会让带内 11.8% 像素落入朱砂），
只能用 `paintWoodOnTone` 保色相明度调制（±约 10% 亮度、不改色相），否则琥珀占比掉出容差。
