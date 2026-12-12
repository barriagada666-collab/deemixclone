# deemix-webui

[![Versión 1.10.0](https://img.shields.io/badge/Versi%C3%B3n-1.10.0-6d28d9?style=for-the-badge&logo=vue.js&logoColor=white&labelColor=3b0a5c)](package.json)
[![Vue 2.7.16](https://img.shields.io/badge/Vue-2.7.16-41b883?style=for-the-badge&logo=vue.js&logoColor=white&labelColor=1b4332)](package.json)
[![Jest 30](https://img.shields.io/badge/Jest-30-c21325?style=for-the-badge&logo=jest&logoColor=white&labelColor=7f1d1d)](package.json)
[![Build: Rollup + esbuild](https://img.shields.io/badge/Build-Rollup%202.79%20%2B%20esbuild%200.28-f59e0b?style=for-the-badge&labelColor=78350f)](COMPILE-UI.md)

Esta es únicamente la interfaz web de deemix; debe usarse con `deemix-gui` o
algo similar. En este repositorio está **incorporada** (`vendored`) bajo
`webui/`, así que no se necesita ningún submodule. Si eres desarrollador web y
quieres contribuir, lee [COMPILE-UI.md](COMPILE-UI.md).

## Funciones "ocultas"

- `CTRL+SHIFT+Backspace` borra todo el contenido de la barra de búsqueda.
- `CTRL+F` enfoca la barra de búsqueda.
- `CTRL+B` muestra/oculta la barra de descargas.
- `ALT+Left` vuelve a la página anterior, si existe (igual que en el navegador).
- `ALT+Right` avanza a la página siguiente, si existe (igual que en el navegador).
- Menú contextual personalizado: en ciertos elementos, como los botones de
  descarga o las portadas de álbumes, aparece un menú propio con más opciones
  en lugar del menú por defecto.

## Stack

| Componente | Versión |
| --- | --- |
| Vue | 2.7.16 (Composition API nativa) |
| Rollup | 2.79 + esbuild 0.28 |
| Jest | 30 |
| ESLint | 8 |

## Dependencias

- Se necesita `rollup-plugin-vue@4.2.0` por
  [este problema](https://github.com/vuejs/rollup-plugin-vue/issues/238).

## Licencia

Este programa es software libre: puedes redistribuirlo o modificarlo bajo los
términos de la GNU General Public License publicada por la Free Software
Foundation, versión 3 o (a tu elección) cualquier versión posterior.

Se distribuye con la esperanza de que sea útil, pero **SIN NINGUNA GARANTÍA**;
ni siquiera la garantía implícita de COMERCIABILIDAD o IDONEIDAD PARA UN
PROPÓSITO PARTICULAR. Consulta la GNU General Public License para más detalles.

Deberías haber recibido una copia de la GNU General Public License junto con
este programa. Si no, consulta <https://www.gnu.org/licenses/>.
