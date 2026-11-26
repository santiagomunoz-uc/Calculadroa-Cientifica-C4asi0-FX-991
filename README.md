# FX-991 Sim

Calculadora científica para Windows inspirada en la distribución de teclas de las calculadoras escolares tipo fx-991. Es un solo `.exe` de unos 120 KB. No necesita instalación ni dependencias: usa el .NET Framework que ya trae Windows.

![captura](docs/screenshot.png)

## Qué hace

- **Pantalla natural**:
  - fracciones apiladas
  - raíces, potencias y log con base
  - plantillas □ que se recorren con las flechas ▲▼◀▶
- **Cálculo**:
  - integral definida (Gauss–Kronrod)
  - derivada numérica
  - sumatoria Σ y productoria Π
  - SOLVE (Newton) y CALC con variables
- **Resultados**:
  - S⇔D (fracción ⇔ decimal) y fracción mixta
  - grados-minutos-segundos
  - ENG y factorización en primos (FACT)
  - división con residuo (÷R)
- **Modos (MENU)**:
  - complejos
  - ecuaciones (sistemas lineales y polinomios hasta grado 4)
  - inecuaciones, razones y matrices
  - vectores, estadística y distribuciones
  - tabla de valores, Base-N y hoja de cálculo
- **Extras**:
  - constantes físicas (CONST)
  - conversiones de unidades (CONV)
  - memorias A–F, x, y, M, y Ans
  - historial con ▲▼

## Uso

**[⬇ Descargar Calc991.exe](https://github.com/santiagomunoz-uc/Calculadroa-Cientifica-C4asi0-FX-991/raw/main/descarga/Calc991.exe)** (≈110 KB)

Ábrelo con doble clic: no se instala ni hay que compilar nada. Funciona en Windows 10 y 11, que ya traen .NET Framework 4.

Como el .exe no está firmado, Windows SmartScreen puede mostrar un aviso. Elige **Más información → Ejecutar de todas formas**.

Atajos de teclado:

| Tecla | Acción |
|---|---|
| `0-9 + - * / ^ ( ) , . ! %` | escribir la expresión |
| `Enter` | calcular (=) |
| `Retroceso` | borrar (DEL) |
| `Esc` | borrar todo (AC) |
| flechas | mover el cursor o recorrer el historial |

## Compilar

Solo se necesita Windows; no hace falta instalar Visual Studio.

```powershell
.\build.ps1          # genera Calc991.exe
.\build.ps1 -Test    # genera calctest.exe y corre las pruebas del motor
```

## Estructura

| Archivo | Contenido |
|---|---|
| `Calc991.cs` | parser y motor numérico, formateo, la ventana principal y los modos |
| `MathDisplay.cs` | maquetación y dibujo de la pantalla natural |
| `Keys.cs` | teclas y pad de flechas dibujados a mano |

## Aviso

Este proyecto es independiente: no tiene relación con Casio Computer Co., Ltd. ni cuenta con su aval. "fx-991" se usa solo para describir el estilo de la calculadora. No incluye código, firmware ni imágenes de terceros.

## Licencia

[MIT](LICENSE)
