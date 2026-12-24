# 🎓 RSTGameTranslation: výuka jazyka ve hrách

[English](README.md) • **Čeština**

Upravená verze programu [RSTGameTranslation](https://github.com/thanhkeke97/RSTGameTranslation) od Thanh Phama. Vznikla pro děti, které hrají hry v angličtině a ještě jí nerozumějí: text si nejdřív zkusí přečíst samy a překlad mají po ruce.

**[Stáhnout pro Windows](https://github.com/jiri-ops/RSTGameTranslation-Learning/releases/latest)**: zip rozbalte mimo Program Files a spusťte `rst.exe`. Nic dalšího se neinstaluje. Program není digitálně podepsaný, takže Windows mohou při prvním spuštění zobrazit varování.

## Jak to funguje
Ve hře mačkejte **F8**:

1. Obraz zamrzne a zvýrazní se texty v originále. Kliknutí na text ho přečte nahlas a přeloží.
2. Ke všemu se přidá překlad: bíle komunitní, žlutě strojový.
3. Návrat do hry (funguje i **Esc**).

Program jen čte obrazovku, do hry nezasahuje. Hra musí běžet v okně nebo v okně bez okrajů.

**Hrajete Subnauticu 2?** Postupujte podle [návodu krok za krokem](guides/subnautica2_cs.md).

## Jazyky
- **Učený jazyk a jazyk překladu** vyberete v hlavním okně jako zdrojový a cílový jazyk. Dvojice s angličtinou je nejlepší, ostatní se překládají přes ni.
- Pro učený jazyk potřebují Windows rozpoznávání textu a hlas: *Nastavení → Čas a jazyk → Jazyk a oblast → Přidat jazyk*.
- Strojový překlad běží offline. Model pro danou dvojici stáhnete v *Nastavení → Překlad → Firefox Translations*.
- **Jazyk rozhraní** přidáte jako soubor `app/Languages/<kód>.json`; v seznamu se objeví sám.

## Komunitní překlady
Komunitní překlady patří svým autorům, proto **nejsou součástí programu**. Je tu jen odkaz a místo, kam si soubory uložíte:

| Hra | Jazyk | Překlad | Složka pro soubory |
|---|---|---|---|
| Subnautica 2 | čeština | [NeonFox Loc na Komunitních překladech](https://komunitni-preklady.org/preklad/subnautica-2) | `app/Learning/Packs/subnautica2/cs/` |

Ve staženém programu je složka hned vedle `rst.exe`, bez `app/`. Stačí soubor `.pak`. Do hry překlad neinstalujte, ta musí zůstat v jazyce, který se učíte. Bez souborů funguje výuka se strojovým překladem.

### Přidání hry nebo jazyka
Vytvořte `app/Learning/Packs/<hra>/pack.json` podle [vzoru](app/Learning/Packs/subnautica2/pack.json):

- `processes`: název programu hry bez `.exe`, může obsahovat `*`,
- `source_language`: jazyk, ze kterého překlad vznikl,
- `translations`: pro každý jazyk `language`, `author` a `url`.

Čtou se nekomprimované soubory `.pak` a `.locres` her na Unreal Engine.

## Sestavení
Potřebujete .NET 9 SDK. Program pak najdete jako `app\rst.exe`.

```powershell
dotnet build RST.csproj -c Release
```
```powershell
dotnet test tests/Learning.Tests
```

## Licence
[GPL-3.0](LICENSE.md), stejně jako původní program. Přehled úprav je v [CHANGES.md](CHANGES.md).
