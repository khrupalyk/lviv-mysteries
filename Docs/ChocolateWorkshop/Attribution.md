# Chocolate Workshop art and reference record

Implementation date: 2026-10-31. Current-project expansion; no separate starter framework is shipped.

## Original shipped art

`Tools/build_chocolate_art.py` authors the mapped geometry, palette atlas, wrapper, recipe, postcard, botanical still-life paintings and decorative rooftop panorama. No pixels or mesh data from reference photographs, commercial packaging, venue logos or the guide's concept illustrations are copied. Models have explicit UV coordinates and normals; import uses point sampling and uncompressed textures without mipmaps. The existing investigator sprites and Cyrillic TMP font remain in use with their existing project attribution.

The supplied addon's JSON is retained under `Docs/ChocolateWorkshop/SuppliedData` as the quest/action contract and comparison reference. Its duplicate player, IMGUI HUD, PlayerPrefs save framework, five generated blockout scenes and untextured OBJ models are not imported into the production build. New runtime pieces use GameRoot, GameState, WorldAction/LMInteractable and the existing Canvas.

## Architectural and visual references

- Supplied **Lviv Chocolate Workshop Unity Art and Build Guide**, pp. 3–8: exterior identity, shop/stair/kitchen, café and terrace composition; pp. 9–12: fictional zone and story layout. The generated boards on pp. 4 and 14 are concept references, not historical photos.
- [Center for Urban History, Serbska 3](https://lia.lvivcenter.org/uk/objects/serbska-3/): three-axis four-storey narrow townhouse; left arch, right shop bay; carved framing; timber stair and skylight. Photo copyright remains with its identified owners; reference-only use.
- [Official building history](https://www.chocolate.lviv.ua/en/news/kamyanytsya-na-serbskiy-3-istoriya-pershoyi-maysterni): former locksmith key and chocolate use from 2009. Reference-only, no logos or photographs packaged.
- [Official refurbishment article, 2026-10-08](https://www.chocolate.lviv.ua/news/ustia-antoniuk): natural material, bentwood seating, textiles and floral details. Individual refurbishment images are material/furniture references, not a verified survey of the current Serbska 3 layout.

The concept's four upper window bays conflict with the architectural inventory. The game uses **three axes**. The interiors, staircase arrangement, preparation bench, recipe symbols, missing card and rooftop comparison are visibly fictional. The panorama is an original decorative illustration, not a surveyed view or archival photograph.

## Offline geography

© OpenStreetMap contributors, ODbL 1.0. Existing local snapshot: `Assets/_LvivMysteries/Data/Geo/district_osm_2026-10-31.osm`; projection/origin unchanged. Building way **40955733** and POI node **2926831790**. The POI is inside the building and is not used as a door. Authored frontage follows edge **498891005 → 498891011**; only its overlapping generated frontage section is suppressed. Other footprint walls and roof remain generated. The right-side portal is placed on accessible street ground at (107.4, -73.3); return spawn is (106.8, -73.7). No raster map tiles are used.

All reference rights are retained by the source owners. Reference-only analysis does not imply permission to redistribute photographs or venue trademarks.

### Panorama bearing correction

The final postcard and decorative panorama place the clock tower to the **left**. Relative to the Serbska 3 anchor (110.6, −70.2), the approximate Ratusha vector is (−110.6, +70.2). At walking-camera yaw 45°, its screen-right projection is (−110.6 − 70.2)/√2 ≈ −127.8 m. This corrects the initial concept's right-side composition. It establishes the relative side only; the fictional terrace layout and painted rooftops are not a surveyed view or a geolocated photograph.
