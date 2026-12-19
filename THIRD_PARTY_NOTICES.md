# Third-Party Notices

Trudograd Utility Suite is distributed under the MIT License (see `LICENSE`).

## NuclearEdition

- Project: Trudograd.NuclearEdition
- Author: Albeoris
- License: MIT License, Copyright (c) 2020 Albeoris
- Source: https://github.com/Albeoris/Trudograd.NuclearEdition

When dialog-check display, condition traversal fixes, lock highlighting or other
adapted code from NuclearEdition is included, the original MIT copyright notice and
permission notice are retained here and in the relevant source files.

```text
MIT License

Copyright (c) 2020 Albeoris

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

## Neutron / NeutronT

- Project: Neutron / NeutronT (ATOM RPG: Trudograd)
- Author: WhatIsSol
- Source: https://www.moddb.com/mods/neutron/
- License status: no license file or open-source grant found in the ModDB page or the
  original ReadMe (`Mod-Version 0.003`, `Game-Version 1.056`).
- The original ReadMe states that the author uploads the mod only to ModDB or Steam
  Workshop. We therefore do **not** redistribute the original DLL, decompiled source or
  assets in this repository unless explicit permission is obtained.

Planned handling:

- Feature ideas/behavior from NeutronT are reimplemented independently for the current
  game version where feasible, with credit to WhatIsSol and a link to the original mod.
- Any direct code reuse or redistribution will wait for written permission and will
  follow the author's requested attribution/license terms.
- A permission request message template is kept in
  `docs/dev/NEUTRON_AUTHOR_REQUEST.md`.

## Runtime dependencies (not redistributed)

- BepInEx 5 (LGPL-2.1) — loading framework; users install it separately.
- Harmony (0Harmony, MIT) — included with BepInEx; not redistributed here.
- Unity / ATOM RPG game assemblies — not redistributed here.
