:: Packages all themes from sources

:: Set 7-Zip path
set PATH=%PATH%;C:\Program Files\7-Zip\

:: Path up twice
cd ..
cd ..

:: Package full themes
7z a -tzip .\FlashDevelop\Bin\Debug\Settings\Themes\FullThemes\DefaultTheme.fdz .\External\Themes\FullThemes\DefaultTheme\* -xr!.empty
7z a -tzip .\FlashDevelop\Bin\Debug\Settings\Themes\FullThemes\LightFlashTheme.fdz .\External\Themes\FullThemes\LightFlashTheme\* -xr!.empty

:: Package syntax themes
7z a -tzip .\FlashDevelop\Bin\Debug\Settings\Themes\SyntaxThemes\DefaultTheme.fdz .\External\Themes\SyntaxThemes\DefaultTheme\* -xr!.empty
7z a -tzip .\FlashDevelop\Bin\Debug\Settings\Themes\SyntaxThemes\LightFlashTheme.fdz .\External\Themes\SyntaxThemes\LightFlashTheme\* -xr!.empty

:: Exit
exit
