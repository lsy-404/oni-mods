# Oxygen Not Included 模组

| 模组 | 目录 | 创意工坊 |
|---|---|---|
| 养殖革命 Ranching Revolution | [RanchPlus](RanchPlus) | [3853150019](https://steamcommunity.com/sharedfiles/filedetails/?id=3853150019) |
| 飞寻机升级 Flydo Upgrades | [FlydoUpgrades](FlydoUpgrades) | [3853181494](https://steamcommunity.com/sharedfiles/filedetails/?id=3853181494) |

## 构建

```powershell
dotnet build <Mod>/<Mod>.csproj -c Release
```

公共的编译设置、游戏程序集引用和 PLib 在 `Directory.Build.props` 里，Release 构建用 `ILRepack.targets` 把 PLib 合并进 `<Mod>/bin/Release/<Mod>.dll`。游戏安装路径不同时用 `-p:GameDir=...` 指定。

## 发布到 Steam 创意工坊

```powershell
./publish.ps1 -Mod RanchPlus -ChangeNote "更新说明"
```

脚本会构建 Release，把模组打包成 GitHub Release 附件（标签 `<Mod>-v<版本>`），再交给上传服务处理：

- 第一次运行时创建创意工坊条目（标题和简介取自 `<Mod>/workshop/english/`，预览图为 `<Mod>/workshop/preview.jpg`），并把条目 ID 写入 `<Mod>/workshop/publishedfileid.txt`；之后只更新内容。
- 每次运行最后，按 `<Mod>/workshop/<Steam 语言名>/` 下的 `title.txt` 和 `description.txt` 写入各语言的标题和简介，再按 `<Mod>/workshop/tags.txt` 设置分类和 DLC 兼容标签。

需要环境变量 `STEAM_UPLOADER_TOKEN`，服务地址默认为 `https://api.leisiyu.dev/platform/steam/workshop`，可用 `-Uploader` 或 `STEAM_UPLOADER_URL` 覆盖。加 `-DryRun` 只构建和打包。

简介里的 DLC 兼容图标在 `docs/badges/`，由 `docs/make-badges.py` 生成。

## 许可证

[GPL-3.0](LICENSE)。各模组打包进 dll 的 PLib 使用 MIT 许可证，见 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。
