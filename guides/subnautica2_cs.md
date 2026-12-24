# Subnautica 2: návod

[English](subnautica2.md) • **Čeština**

Hrajte Subnauticu 2 v angličtině a překlad si zobrazte, jen když ho potřebujete. Postup je stejný pro Steam i Epic.

Potřebujete 64bitové Windows 10 (2004) nebo 11.

## 1. Získejte program
1. Z [posledního vydání](https://github.com/jiri-ops/RSTGameTranslation-Learning/releases/latest) stáhněte `RSTGameTranslation-Learning-….zip`.
2. Celý zip rozbalte tam, kam smíte zapisovat, třeba do Dokumentů, ne do Program Files.

Program není digitálně podepsaný, takže Windows mohou při prvním spuštění `rst.exe` zobrazit varování.

## 2. Připravte Windows
Přidejte angličtinu: *Nastavení → Čas a jazyk → Jazyk a oblast → Přidat jazyk → English (United States)*, včetně rozpoznávání textu a převodu textu na řeč. Když něco chybí, program to napíše.

## 3. Nastavte jazyky
1. Spusťte `rst.exe`. V hlavním okně zvolte jako zdrojový jazyk **angličtinu** a jako cílový **češtinu**.
2. Offline model pro překlad do češtiny je už přibalený, přeloží texty, které v komunitní češtině nejsou. Pro jiný jazyk ho stáhněte v **Nastavení → Překlad**: zvolte **Firefox Translations** a klikněte na **Stáhnout**.

## 4. Přidejte komunitní češtinu (nepovinné)
1. Stáhněte ji z [Komunitních překladů](https://komunitni-preklady.org/preklad/subnautica-2). Autoři: NeonFox Loc (FireFOXX, Matrixcz, Hermes).
2. Soubor `Subnautica2-Windows_P.pak` zkopírujte do `Learning\Packs\subnautica2\cs\` vedle `rst.exe`. Pokud složka `cs` neexistuje, vytvořte ji. Soubory `.ucas` a `.utoc` nejsou potřeba.

Soubory patří svým autorům, proto je prosím nešiřte dál. Web může upozornit, že překlad neodpovídá aktuální verzi hry. To se týká instalace do hry; tady se změněné texty prostě přeloží strojově.

## 5. Nastavte hru
- Jazyk hry přepněte na **angličtinu**.
- Hru spusťte v **okně** nebo v **okně bez okrajů**, ne ve výhradním režimu celé obrazovky.
- **Komunitní češtinu do hry neinstalujte.** Pokud už v ní je, přesuňte ze složky hry `Subnautica2\Content\Paks` jinam tři soubory: `Subnautica2-Windows_P.pak`, `.ucas` a `.utoc`. Ve Steamu složku najdete přes pravé tlačítko na hře a *Spravovat → Procházet místní soubory*.

## 6. Hrajte
Nechte `rst.exe` běžet, tlačítko Spustit není potřeba. Ve hře mačkejte **F8**:

| Stisk | Co se stane |
|---|---|
| 1. | Obraz zamrzne a zvýrazní se anglické texty. Zkuste je přečíst. Kliknutí na text ho přečte nahlas a přeloží. |
| 2. | Přeloží se všechno: bíle komunitní překlad, žlutě strojový. |
| 3. nebo **Esc** | Návrat do hry. |

Zamrzne jen obraz, **hra může běžet dál**. F8 proto mačkejte na bezpečném místě. Klávesu změníte v **Nastavení → Zkratky**.

## Když něco nefunguje
| Problém | Co s tím |
|---|---|
| Všechno je žlutě | Program nenašel komunitní `.pak`, zkontrolujte krok 4. |
| Některé texty nemají překlad | Stáhněte offline model, krok 3. |
| „Windows zatím neumí číst tento jazyk“ nebo chybí hlas | Přidejte ve Windows angličtinu, krok 2. |
| Obraz je černý nebo se hra minimalizuje | Přepněte hru do okna bez okrajů. |
| Texty ve hře jsou už česky | Čeština je pořád nainstalovaná ve hře, krok 5. |

*Čtení a překlad jsou vyzkoušené na snímcích ze hry, zatím ne přímo nad běžící hrou. Když něco nefunguje, [napište to do Issues](https://github.com/jiri-ops/RSTGameTranslation-Learning/issues).*
