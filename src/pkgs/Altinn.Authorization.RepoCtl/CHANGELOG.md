# Changelog

## [2.2.2](https://github.com/Altinn/altinn-authorization-utils/compare/pkg/RepoCtl-v2.2.1...pkg/RepoCtl-v2.2.2) (2026-12-08)


### Bug Fixes

* **repoctl:** set FormatTimeBuild during formatting ([#823](https://github.com/Altinn/altinn-authorization-utils/issues/823)) ([bea88d7](https://github.com/Altinn/altinn-authorization-utils/commit/bea88d76758db5543ab6135180f5631ae44c1a7a))

## [2.2.1](https://github.com/Altinn/altinn-authorization-utils/compare/pkg/RepoCtl-v2.2.0...pkg/RepoCtl-v2.2.1) (2026-11-17)


### Bug Fixes

* **msbuild:** restore environment after locator registration ([#806](https://github.com/Altinn/altinn-authorization-utils/issues/806)) ([8784829](https://github.com/Altinn/altinn-authorization-utils/commit/87848291273b73cafe4274aa44db43b373f1691d)), closes [#805](https://github.com/Altinn/altinn-authorization-utils/issues/805)

## [2.2.0](https://github.com/Altinn/altinn-authorization-utils/compare/pkg/RepoCtl-v2.1.0...pkg/RepoCtl-v2.2.0) (2026-10-23)


### Features

* add pr title diagnostics ([#799](https://github.com/Altinn/altinn-authorization-utils/issues/799)) ([8d15cd5](https://github.com/Altinn/altinn-authorization-utils/commit/8d15cd55730723edbce78abafc44eb7505c90b86))
* configure colors for repository vertical labels ([#795](https://github.com/Altinn/altinn-authorization-utils/issues/795)) ([9545385](https://github.com/Altinn/altinn-authorization-utils/commit/95453856bd425169386c41c170964e6561fc273b))
* expose changed files for an explicit pull request ([#794](https://github.com/Altinn/altinn-authorization-utils/issues/794)) ([085438e](https://github.com/Altinn/altinn-authorization-utils/commit/085438e226646f8919a4d3225bf2d4789def375c))

## [2.1.0](https://github.com/Altinn/altinn-authorization-utils/compare/pkg/RepoCtl-v2.0.0...pkg/RepoCtl-v2.1.0) (2026-10-13)


### Features

* detect bom ([#753](https://github.com/Altinn/altinn-authorization-utils/issues/753)) ([77900b3](https://github.com/Altinn/altinn-authorization-utils/commit/77900b3f880121b257e89a12414b2993025a54e3))

## [2.0.0](https://github.com/Altinn/altinn-authorization-utils/compare/pkg/RepoCtl-v1.2.0...pkg/RepoCtl-v2.0.0) (2026-10-08)


### ⚠ BREAKING CHANGES

* new naming/slug defaults ([#745](https://github.com/Altinn/altinn-authorization-utils/issues/745))
* make repository loader internal ([#707](https://github.com/Altinn/altinn-authorization-utils/issues/707))

### Features

* add diagnostic-producing repository checks ([#731](https://github.com/Altinn/altinn-authorization-utils/issues/731)) ([a574218](https://github.com/Altinn/altinn-authorization-utils/commit/a5742186e0670db10c153cb613c8f0eaa9b3f94c))
* add MSBuild diagnostic parser with canonical error tests ([#724](https://github.com/Altinn/altinn-authorization-utils/issues/724)) ([d81aeb0](https://github.com/Altinn/altinn-authorization-utils/commit/d81aeb075d15f283fe572252d398a4c9c5d5ed4f))
* add repository diagnostic model ([#725](https://github.com/Altinn/altinn-authorization-utils/issues/725)) ([581552c](https://github.com/Altinn/altinn-authorization-utils/commit/581552c861f533322b0e055d297181b9bc66d0ca))
* add service for getting changed files on CI ([#737](https://github.com/Altinn/altinn-authorization-utils/issues/737)) ([8c520e5](https://github.com/Altinn/altinn-authorization-utils/commit/8c520e576b7c4b3bee775c1944bd2387ac36717b))
* add vertical set builder ([#721](https://github.com/Altinn/altinn-authorization-utils/issues/721)) ([a1f8ab5](https://github.com/Altinn/altinn-authorization-utils/commit/a1f8ab51ecec037252535b2e18794ce3bb6e87e5))
* make repository loader internal ([#707](https://github.com/Altinn/altinn-authorization-utils/issues/707)) ([4b7ef02](https://github.com/Altinn/altinn-authorization-utils/commit/4b7ef025d0c6fe86072ca9e93bb54d1c01fc4d42))
* new naming/slug defaults ([#745](https://github.com/Altinn/altinn-authorization-utils/issues/745)) ([3734b68](https://github.com/Altinn/altinn-authorization-utils/commit/3734b6814cd63f6e0cfcaa280403430ad5002350))
* register repoctl GitHub services ([#739](https://github.com/Altinn/altinn-authorization-utils/issues/739)) ([2a907f2](https://github.com/Altinn/altinn-authorization-utils/commit/2a907f2e50a231e75ae85e07e1a365460530ba10))
* retain repository loader diagnostics ([#730](https://github.com/Altinn/altinn-authorization-utils/issues/730)) ([0fb188b](https://github.com/Altinn/altinn-authorization-utils/commit/0fb188b63f00de56637019c85b7682d72b791816))
* support MSBuild target execution ([#723](https://github.com/Altinn/altinn-authorization-utils/issues/723)) ([44d6456](https://github.com/Altinn/altinn-authorization-utils/commit/44d6456d206c6ea6294978502ece8ec529b51e4c))

## [1.2.0](https://github.com/Altinn/altinn-authorization-utils/compare/pkg/RepoCtl-v1.1.0...pkg/RepoCtl-v1.2.0) (2026-08-31)


### Features

* add delegating stream helper ([#691](https://github.com/Altinn/altinn-authorization-utils/issues/691)) ([f1b1d46](https://github.com/Altinn/altinn-authorization-utils/commit/f1b1d46f15ad726117059c20704897e90b8ef810))
* add find-file helpers ([#692](https://github.com/Altinn/altinn-authorization-utils/issues/692)) ([8f0eaa6](https://github.com/Altinn/altinn-authorization-utils/commit/8f0eaa6a0f5013bb288bb676e973519b48da8171))
* add release-please config models ([#688](https://github.com/Altinn/altinn-authorization-utils/issues/688)) ([1afd613](https://github.com/Altinn/altinn-authorization-utils/commit/1afd6135bb3621c33499363a015423dc132425ad))
* add release-please vertical-id format ([#689](https://github.com/Altinn/altinn-authorization-utils/issues/689)) ([04a4d97](https://github.com/Altinn/altinn-authorization-utils/commit/04a4d9728714ce6cc55e7ef23ba7ea9e062e1a0d))
* add relpath to verticals ([#690](https://github.com/Altinn/altinn-authorization-utils/issues/690)) ([b1a9898](https://github.com/Altinn/altinn-authorization-utils/commit/b1a9898fdafab02fc2ff9eb1bdcf906a568de109))

## [1.1.0](https://github.com/Altinn/altinn-authorization-utils/compare/pkg/RepoCtl-v1.0.1...pkg/RepoCtl-v1.1.0) (2026-08-28)


### Features

* add dev-dependency support ([#682](https://github.com/Altinn/altinn-authorization-utils/issues/682)) ([8c2e17c](https://github.com/Altinn/altinn-authorization-utils/commit/8c2e17c65d5c168370ea08b27a5e4fd023e9799c))

## [1.0.1](https://github.com/Altinn/altinn-authorization-utils/compare/Altinn.Authorization.RepoCtl-v1.0.0...Altinn.Authorization.RepoCtl-v1.0.1) (2026-08-27)


### Bug Fixes

* vertical kind dir-names should be plural ([#679](https://github.com/Altinn/altinn-authorization-utils/issues/679)) ([798b574](https://github.com/Altinn/altinn-authorization-utils/commit/798b5744e0b66ed02ad9f75fe6b9e446190e1b15))

## 1.0.0 (2026-08-25)


### Features

* add argument preprocessor support ([#659](https://github.com/Altinn/altinn-authorization-utils/issues/659)) ([61e0466](https://github.com/Altinn/altinn-authorization-utils/commit/61e0466dff0f745adf1d5349e29df5548dd42b8c))
* add initial operations ([#665](https://github.com/Altinn/altinn-authorization-utils/issues/665)) ([3bdd3dc](https://github.com/Altinn/altinn-authorization-utils/commit/3bdd3dc7aae9a80eeeb702cd1436e90d165244e1))
* github actions utils ([#663](https://github.com/Altinn/altinn-authorization-utils/issues/663)) ([a732a70](https://github.com/Altinn/altinn-authorization-utils/commit/a732a706394cde3b8aca04495c0256b2eb9951e8))
* repoctl ([#649](https://github.com/Altinn/altinn-authorization-utils/issues/649)) ([69b6789](https://github.com/Altinn/altinn-authorization-utils/commit/69b678902261cf2bca705a3c9f9fb7a2a07c8893))
