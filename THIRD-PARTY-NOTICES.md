# Third-party notices

PoE Helper is licensed under the [MIT License](LICENSE). It uses or downloads the following third-party content,
which is **not** covered by that license.

## Libraries

| Package | License |
|---|---|
| [MaterialDesignThemes](https://github.com/MaterialDesignInXAML/MaterialDesignInXamlToolkit) | MIT |
| [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet) | MIT |
| [Microsoft.Extensions.Hosting, Logging](https://github.com/dotnet/runtime) | MIT |
| [xUnit.net](https://github.com/xunit/xunit) (tests only) | Apache 2.0 |
| [Verify](https://github.com/VerifyTests/Verify) (tests only) | MIT |
| [Microsoft.NET.Test.Sdk](https://github.com/microsoft/vstest) (tests only) | MIT |

## Data

### Path of Levelling 2

Zone notes and layout images for PoE 2 campaign hints come from
[Path of Levelling 2](https://github.com/Kami-Guru/path-of-levelling-2) by Jared Andre Rabie, MIT License.
The notes are embedded in `src/PoeHelper.Infrastructure/Zones/zone-guide.json`; the full license text is in
`src/PoeHelper.Infrastructure/Zones/zone-guide.LICENSE.txt` and is also shown in the app. Layout images are downloaded
from that repository on first use.

### poe2db.tw

Item class mod tables are downloaded at runtime from [poe2db.tw](https://poe2db.tw) and cached on the user's machine.
They are licensed under [CC BY-NC-SA 4.0](https://creativecommons.org/licenses/by-nc-sa/4.0/); the app names the
source next to the data. Cached copies used as test fixtures (`tests/PoeHelper.Tests/Fixtures/poe2db`) are under the
same license. Mod weights are community estimates.

### poe.ninja

Prices are downloaded at runtime from [poe.ninja](https://poe.ninja). A snapshot used as a test fixture
(`tests/PoeHelper.Tests/Fixtures/ninja`) remains the property of poe.ninja.

## Game content

Path of Exile, item names, mod texts, currency and item icons, and the screenshots in `docs/images` are
© Grinding Gear Games. Icons in `src/PoeHelper.App/Assets` (the application icon is the Mirror of Kalandra) were taken
from game art via poe2db; currency icons are downloaded from the game CDN at runtime. Item texts and trade API data in
the test fixtures are game content.

This product isn't affiliated with or endorsed by Grinding Gear Games in any way.
