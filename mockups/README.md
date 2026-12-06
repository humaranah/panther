# Mockups de Panther

HTML/CSS estático que imita WinUI 3. Sin build ni dependencias: abre `index.html` en el navegador.

## Estructura

| Ruta | Contenido |
| --- | --- |
| `index.html` | Visor: pantalla, ancho de ventana y tema |
| `screens/` | Una página por pantalla (solo el contenido del `Frame`) |
| `js/shell.js` | Barra de título, `NavigationView` y `PlayerControl` |
| `js/library.js` | Cambio de sección en Library |
| `js/settings.js` | Interacción simulada de las carpetas de música |
| `css/tokens.css` | Colores, radios y fuentes con los nombres de WinUI |
| `css/controls.css` | Controles reutilizables |
| `css/app.css` | Layout de la ventana y modo compacto (< 600 px) |

## Equivalencias

| Mockup | WinUI 3 |
| --- | --- |
| `.button`, `.button.accent` | `Button`, `AccentButtonStyle` |
| `.button[aria-pressed]` | `ToggleButton` |
| `.slider` | `Slider` |
| `.nav-item` | `NavigationViewItem` |
| `.tabview`, `.tab` | `TabView`, `TabViewItem` |
| `.list-item` | `ListView` |
| `.gridview`, `.tile` | `GridView` |
| `.settings-card` | `SettingsCard` (Windows Community Toolkit) |
| `.expander` | `Expander` / `SettingsExpander` (Toolkit) |
| `.progress-ring` | `ProgressRing` |
| `.combobox`, `.toggle` | `ComboBox`, `ToggleSwitch` |
| `.icon` | `FontIcon` (mismo codepoint que `Glyph`) |

## Nueva pantalla

Copia un archivo de `screens/`, cambia `data-page` y el contenido de `<main>`.
Si debe aparecer en la navegación, añádela en `js/shell.js` y en el selector de `index.html`.

## Límites

Es una aproximación: Mica, las animaciones y los estados de los controles no son exactos.
El logo y la fuente de iconos se leen de `../source/Panther.App.Windows/Assets/`.
