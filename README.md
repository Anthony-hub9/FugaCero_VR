# FugaCero VR

Simulador de Realidad Virtual en **Unity 6 + XR Interaction Toolkit** para entrenar el protocolo seguro ante una fuga de gas LP/natural en el hogar.

## Equipo (ESCOM - IPN)
- Acevedo Cárdenas Anthony Gael
- Barrera Puente Eric Alejandro
- Andrés David Galicia Rodríguez
- Domínguez Puente Miguel Ángel

## Escenas incluidas (5 casas jugables)
1. `CocinaFuga.unity` — Casa original (1 piso, 12 × 12 m)
2. `Casa1_Departamento.unity` — Departamento moderno (1 piso, 10 × 9 m)
3. `Casa2_Familiar.unity` — Casa familiar con 3 recámaras y garaje (1 piso, 14 × 12 m)
4. `Casa3_DosPisos.unity` — Casa residencial de 2 pisos con escalera (9 × 11 m por planta)
5. `Casa4_ResidenciaLujo.unity` — Residencia grande de 2 pisos (12 × 13 m por planta)

## Cómo abrirlo
1. Clona este repositorio.
2. Ábrelo desde **Unity Hub → Add project from disk** con **Unity 6**.
3. Abre `Assets/Scenes/CocinaFuga.unity` (o cualquiera de las 5 escenas) y presiona **Play**.

## Controles
- **PC (sin visor VR — XR Device Simulator automático):**
  - `1` = Modo Entrenamiento (con guía) | `2` = Modo Evaluación
  - `W A S D` + Mouse = Moverse y mirar
  - `F` = Interactuar (cerrar llave de gas, abrir ventanas/puerta, tomar celular, apagador)
  - `1` o `C` = Llamar a Bomberos (con celular en mano)
  - `2` o `V` = Llamar a Policía (con celular en mano)
  - `R` = Reiniciar
- **Visor VR:** apunta y presiona **GRIP** para interactuar/agarrar y **GATILLO** para llamar con el celular.
