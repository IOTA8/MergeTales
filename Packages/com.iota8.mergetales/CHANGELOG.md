# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added

- Week-0 package skeleton: Core, Data, Save, View, Editor and test assemblies with placeholder types.

### Fixed

- Test asmdefs no longer list `UnityEngine.TestRunner` / `UnityEditor.TestRunner` beside `optionalUnityReferences: ["TestAssemblies"]`. Unity 6 treats that as a duplicate-reference compiler error.
