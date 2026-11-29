# HOI4 自动存档助手（纯本地离线版）

[![Release](https://img.shields.io/github/v/release/chihirovogel-blip/hoi4-autosave)](https://github.com/chihirovogel-blip/hoi4-autosave/releases)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)

面向《钢铁雄心4》（Hearts of Iron IV）的轻量级本地自动存档备份与回档工具，基于 Windows 原生 .NET Framework + WPF 构建，单文件免安装、**100% 纯本地离线运行**，无任何联网请求。

仓库地址：[https://github.com/chihirovogel-blip/hoi4-autosave](https://github.com/chihirovogel-blip/hoi4-autosave)

---

## 核心特性

* **纯本地离线**：零网络请求、无远程验证或强制弹窗更新，随时打开可用。
* **自动监听与写入稳定防损坏**：自动定位 `%USERPROFILE%\Documents\Paradox Interactive\Hearts of Iron IV\save games`，结合 `FileSystemWatcher` 与轮询兜底检测 `autosave.hoi4` 变更，确认游戏写入完成后再流式复制到程序同级的 `local\` 目录，并自动去重。
* **自动解析国家与游戏内时间**：流式读取明文存档（`HOI4txt`）头部提取 `player` 与 `date`，映射中文国名并按备份时间倒序显示；遇到二进制存档（`HOI4bin`）也能优雅降级正常备份，不会崩溃。
* **可选监听全部存档（含铁人模式）**：默认仅监听 `autosave.hoi4`，勾选“同时备份铁人/其他 `.hoi4` 存档”后，除 `myw-*` 外的其他存档写入时也会自动留存历史快照。
* **一键导入回档（`myw-*`）**：点击列表右侧【导入】，即可把选中快照复制为游戏存档目录下的 `myw-*.hoi4`，在游戏内【载入游戏】即可直接读取。
* **快照轮转与检索**：支持设置最大保留数量（`50 / 99 / 200 / 500`），超出上限自动清理最旧快照；支持按国家名、TAG 或日期实时搜索筛选。
* **环境配置检测与一键修复**：自动检测 `settings.txt` 中的 `save_as_binary` 与 `autosave` 设置，支持一键备份为 `settings.txt.bak` 并切换为明文与月度自动存档。
* **控制台指令速查**：内置常用 HOI4 控制台指令列表，支持一键复制。

---

## 下载与使用

### 1. 直接下载（推荐）
前往 [Releases 页面](https://github.com/chihirovogel-blip/hoi4-autosave/releases) 下载最新编译好的 `HOI4AutoSave.exe`，放到任意可写目录（无需安装）双击即可运行。

### 2. 日常使用流程
1. 在启动游戏前（或游戏运行中）打开 `HOI4AutoSave.exe`。
2. 游玩过程中，游戏每次生成或更新 `autosave.hoi4` 时，右侧列表会自动保留一份带国家与游戏内时间的历史快照。
3. 需要回档时，在右侧列表找到对应时间点点击 **【导入】**。
4. 切回游戏，打开 **【菜单】→【载入游戏】**，选择以 **`myw-`** 开头的存档载入即可。

---

## 自行编译（Windows）

本项目使用 Windows 系统自带的 .NET Framework 4.x 编译器（`csc.exe`）直接编译，**无需额外安装 Visual Studio 或 .NET SDK**：

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

编译成功后将在当前目录生成绿色单文件 `HOI4AutoSave.exe`。

## 运行自检

```powershell
.\HOI4AutoSave.exe --self-test
```

自检将在系统临时目录中模拟存档环境，依次验证配置检测与修复、`HOI4txt` / `HOI4bin` 头部解析、自动备份与去重、轮转上限清理、`myw-*` 导入、删除清理及 WPF 界面数据绑定，完成后自动清理临时文件。

---

## 开源协议

本项目基于 [MIT License](LICENSE) 开源。
