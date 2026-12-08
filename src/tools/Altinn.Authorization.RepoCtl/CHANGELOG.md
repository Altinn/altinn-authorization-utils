# Changelog

## [2.3.1](https://github.com/Altinn/altinn-authorization-utils/compare/tool/RepoCtl-v2.3.0...tool/RepoCtl-v2.3.1) (2026-12-08)


### Bug Fixes

* **repoctl:** set FormatTimeBuild during formatting ([#823](https://github.com/Altinn/altinn-authorization-utils/issues/823)) ([bea88d7](https://github.com/Altinn/altinn-authorization-utils/commit/bea88d76758db5543ab6135180f5631ae44c1a7a))

## [2.3.0](https://github.com/Altinn/altinn-authorization-utils/compare/tool/RepoCtl-v2.2.1...tool/RepoCtl-v2.3.0) (2026-11-26)


### Features

* **repoctl:** queue deployments after manifest promotion ([#818](https://github.com/Altinn/altinn-authorization-utils/issues/818)) ([b7904ab](https://github.com/Altinn/altinn-authorization-utils/commit/b7904ab92a03afa459a9e896ad05717799d3efab))

## [2.2.1](https://github.com/Altinn/altinn-authorization-utils/compare/tool/RepoCtl-v2.2.0...tool/RepoCtl-v2.2.1) (2026-11-17)


### Bug Fixes

* preserve caller environment in repoctl dotnet commands ([#808](https://github.com/Altinn/altinn-authorization-utils/issues/808)) ([8ae972e](https://github.com/Altinn/altinn-authorization-utils/commit/8ae972e8e588d4ead8dab20be7a6588f7642e34c)), closes [#805](https://github.com/Altinn/altinn-authorization-utils/issues/805)

## [2.2.0](https://github.com/Altinn/altinn-authorization-utils/compare/tool/RepoCtl-v2.1.0...tool/RepoCtl-v2.2.0) (2026-10-23)


### Features

* add `ci deploy-apps` command to promote DIS manifests ([#766](https://github.com/Altinn/altinn-authorization-utils/issues/766)) ([3bb3f12](https://github.com/Altinn/altinn-authorization-utils/commit/3bb3f12c3626b633ac603f4af0b0c502b16bb7c6))
* add `ci draft-release` command ([#770](https://github.com/Altinn/altinn-authorization-utils/issues/770)) ([f42fad4](https://github.com/Altinn/altinn-authorization-utils/commit/f42fad452efa4f8dc8c059077ab731d0ac58c411))
* add CI pull request autolabeling ([#796](https://github.com/Altinn/altinn-authorization-utils/issues/796)) ([021b87a](https://github.com/Altinn/altinn-authorization-utils/commit/021b87a9d31333d2e5342b54b24f9e4cb0e1bdb6))
* add command for tagging app-images in ci ([#777](https://github.com/Altinn/altinn-authorization-utils/issues/777)) ([06f7a81](https://github.com/Altinn/altinn-authorization-utils/commit/06f7a817933001a469a66ab80d55a8930a0e2759))
* add more ways to resolve verticals ([#772](https://github.com/Altinn/altinn-authorization-utils/issues/772)) ([c273720](https://github.com/Altinn/altinn-authorization-utils/commit/c27372002863150eb33c701984320ea20c523ee8))
* allow nonzero calendar version suffixes with leading zeros ([#775](https://github.com/Altinn/altinn-authorization-utils/issues/775)) ([8261b32](https://github.com/Altinn/altinn-authorization-utils/commit/8261b32ee7d05752703e0c127b3a17b320fd39bf))
* export vars also to github output ([#778](https://github.com/Altinn/altinn-authorization-utils/issues/778)) ([0f91f40](https://github.com/Altinn/altinn-authorization-utils/commit/0f91f40b407c532bc3d143f70f91102e72d9c7df))
* pass display context to default value help callbacks ([#780](https://github.com/Altinn/altinn-authorization-utils/issues/780)) ([7f76b07](https://github.com/Altinn/altinn-authorization-utils/commit/7f76b07509a0f7c0862080b4310cbb17bf30f6a3))
* validate pr title ([#800](https://github.com/Altinn/altinn-authorization-utils/issues/800)) ([6c4fd46](https://github.com/Altinn/altinn-authorization-utils/commit/6c4fd461ab33f4aed713952478b241507fb55afa))


### Bug Fixes

* retag manifest artifacts with Flux ([#792](https://github.com/Altinn/altinn-authorization-utils/issues/792)) ([747f174](https://github.com/Altinn/altinn-authorization-utils/commit/747f1747f519440a66e8d567a37d0bb2929a4631))

## [2.1.0](https://github.com/Altinn/altinn-authorization-utils/compare/tool/RepoCtl-v2.0.2...tool/RepoCtl-v2.1.0) (2026-10-13)


### Features

* export changelog paths ([#754](https://github.com/Altinn/altinn-authorization-utils/issues/754)) ([cc1615f](https://github.com/Altinn/altinn-authorization-utils/commit/cc1615f81012e6fd025eb68d5bdc66564f208c01))
* print exported env vars ([#756](https://github.com/Altinn/altinn-authorization-utils/issues/756)) ([0908ef4](https://github.com/Altinn/altinn-authorization-utils/commit/0908ef4b2e4dc94146ea054677ed3eff5bf57e90))

## [2.0.2](https://github.com/Altinn/altinn-authorization-utils/compare/tool/RepoCtl-v2.0.1...tool/RepoCtl-v2.0.2) (2026-10-09)


### Bug Fixes

* include shortSlug in matrix ([#751](https://github.com/Altinn/altinn-authorization-utils/issues/751)) ([3f2f978](https://github.com/Altinn/altinn-authorization-utils/commit/3f2f97805e03fc7d07d22095d7118aa4894a534d))

## [2.0.1](https://github.com/Altinn/altinn-authorization-utils/compare/tool/RepoCtl-v2.0.0...tool/RepoCtl-v2.0.1) (2026-10-09)


### Bug Fixes

* add readme to repoctl ([#749](https://github.com/Altinn/altinn-authorization-utils/issues/749)) ([c63457d](https://github.com/Altinn/altinn-authorization-utils/commit/c63457d001b2521dfcc54d36403124634f0817fa))

## [2.0.0](https://github.com/Altinn/altinn-authorization-utils/compare/tool/RepoCtl-v1.2.0...tool/RepoCtl-v2.0.0) (2026-10-08)


### ⚠ BREAKING CHANGES

* new naming/slug defaults ([#745](https://github.com/Altinn/altinn-authorization-utils/issues/745))

### Features

* add repository diagnostic model ([#725](https://github.com/Altinn/altinn-authorization-utils/issues/725)) ([581552c](https://github.com/Altinn/altinn-authorization-utils/commit/581552c861f533322b0e055d297181b9bc66d0ca))
* add service for getting changed files on CI ([#737](https://github.com/Altinn/altinn-authorization-utils/issues/737)) ([8c520e5](https://github.com/Altinn/altinn-authorization-utils/commit/8c520e576b7c4b3bee775c1944bd2387ac36717b))
* build vertical containers with repoctl ([#743](https://github.com/Altinn/altinn-authorization-utils/issues/743)) ([113b96a](https://github.com/Altinn/altinn-authorization-utils/commit/113b96a4505a15dae72e75a5f6cc4645e42af606))
* detect changed verticals within repoctl ([#741](https://github.com/Altinn/altinn-authorization-utils/issues/741)) ([cbcfb82](https://github.com/Altinn/altinn-authorization-utils/commit/cbcfb8217a5c2388b7135e43046d43680beda6c6))
* export vertical metadata for CI ([#742](https://github.com/Altinn/altinn-authorization-utils/issues/742)) ([36436da](https://github.com/Altinn/altinn-authorization-utils/commit/36436dafae59f3a9c9bb1fb02d694e63773e53cf))
* new naming/slug defaults ([#745](https://github.com/Altinn/altinn-authorization-utils/issues/745)) ([3734b68](https://github.com/Altinn/altinn-authorization-utils/commit/3734b6814cd63f6e0cfcaa280403430ad5002350))


### Bug Fixes

* add eng dir to shared filters ([#705](https://github.com/Altinn/altinn-authorization-utils/issues/705)) ([a6f1fbc](https://github.com/Altinn/altinn-authorization-utils/commit/a6f1fbc5863439142a0bafb0a5043808816f044b))
* get-path-filters on filtered sets ([#699](https://github.com/Altinn/altinn-authorization-utils/issues/699)) ([b73a2a0](https://github.com/Altinn/altinn-authorization-utils/commit/b73a2a0333235817435edf1da731f947fdc2692d))
* release-please config validation ([#702](https://github.com/Altinn/altinn-authorization-utils/issues/702)) ([986378e](https://github.com/Altinn/altinn-authorization-utils/commit/986378ec60ccdc1050f0a1236f2b4708134b85e6))

## [1.2.0](https://github.com/Altinn/altinn-authorization-utils/compare/tool/RepoCtl-v1.1.0...tool/RepoCtl-v1.2.0) (2026-08-31)


### Features

* add release-please config commands ([#693](https://github.com/Altinn/altinn-authorization-utils/issues/693)) ([89d3723](https://github.com/Altinn/altinn-authorization-utils/commit/89d3723e510dcab214e7050f3f788712a2928789))

## [1.1.0](https://github.com/Altinn/altinn-authorization-utils/compare/tool/RepoCtl-v1.0.1...tool/RepoCtl-v1.1.0) (2026-08-28)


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
