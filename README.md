# Tern Hover Focus

**鼠标移进 [Tern](https://build.stencil.so/tern)，直接打字，省掉那一下点击。** 只激活 Tern，不改变其他软件的操作习惯。

我的左边是一块竖屏，专门放 Tern，右边的主屏用来写代码。好几次想问个问题，鼠标都已经移到左边了，打完半句话，才发现字全写进了右边的代码里。

Windows 自带的「悬停激活窗口」会影响所有窗口。我只想让 Tern 这样，所以做了这个插件。

[安装](#安装) · [试一下](#试一下) · [暂停、更新和卸载](#暂停更新和卸载) · [常见问题](#常见问题)

![双屏示意图：鼠标从右边的编辑器移到左边的 Tern，键盘输入随之切到当前对话](assets/hover-focus.svg)

## 安装

在 **Windows 本机**的终端里运行，需要有 Tern 和 Git：

```shell
tern plugin install github.com/Error2148/tern-hover-focus
```

打开 Tern 的「设置 → 插件」，看到 **Hover Focus** 显示「就绪」且开关已打开即可。首次加载会在本机编译一个小程序，稍等片刻再试。

![Tern 插件设置实拍：加载插件和 Hover Focus 均已开启，状态为就绪](assets/settings.png)

不用指定哪块屏幕，也不依赖 omp 或 [omp Desk](https://github.com/Error2148/omp-desktop-plugin)。单屏把两个窗口并排放，同样可以用。

## 试一下

下面是我在 **Windows 11 x64、Tern 1.0.1** 上用计算器做的双屏测试。用计算器的好处是，即使字打错了地方，也不会改到手上的代码。

1. 在 Tern 里打开一个终端，或者把光标放在 omp 对话输入框里。
2. 点一下另一个屏幕上的计算器，按 `6`。
3. 把鼠标移到 Tern 的**正文区域**，不点鼠标，直接按 `3`、`1`，不用回车。

实测终端和 omp 输入框里都能看到 `31`，计算器仍然是 `6`。关掉插件再试，按下第一个 `3` 时，计算器就变成了 `63`。

**移回主屏时，键盘不会自动跟回去。** 想继续写代码，还是点一下编辑器，或者用 `Alt+Tab` 切回去。只把鼠标移出 Tern 看一眼别的窗口，不会打断正在输入的内容。

## 暂停、更新和卸载

**暂停**：在「设置 → 插件」里关掉 **Hover Focus** 这一行。上面的「加载插件」是总开关，不需要动它。

**更新**：重新安装，加上 `--force`：

```shell
tern plugin install github.com/Error2148/tern-hover-focus --force
```

**卸载**：使用插件 ID，而不是设置页里的显示名称：

```shell
tern plugin remove tern-hover-focus
```

## 常见问题

**鼠标经过侧栏，会切到别的对话吗？**

不会。插件只激活窗口，不模拟点击，不选择鼠标下面的标签、分屏或输入框。原来在终端里打字，回来后就接着在那个终端里打字。

**鼠标一直停在 Tern 上，会不会反复抢走键盘？**

不会。Tern 拿到焦点后，用 `Alt+Tab` 切走，只要鼠标不动，就不会切回来。关掉打断你的弹窗后，在 Tern 里动一下鼠标就能再次请求激活，不用先移出窗口。按住鼠标键拖动时不切换。

**移进来了，为什么偶尔还得点一下？**

刚点完主屏就移回 Tern 时，Windows 可能[拒绝后台程序激活窗口](https://learn.microsoft.com/zh-cn/windows/win32/api/winuser/nf-winuser-setforegroundwindow)，转而让任务栏图标闪烁。插件会先检查能否切换，允许时立即激活；暂时不允许时，在接下来的 1.5 秒内重试，避免反复触发任务栏提醒。移出 Tern、按下鼠标键或切换前台窗口，都会取消这次重试。

如果系统仍不允许切换，先关掉打开的菜单，在 Tern 正文里动一下鼠标，或者直接点一下。插件不会拦截或补发已经打出去的字。

如果一直没有反应，检查「设置 → 插件」里的状态，点一次「重新加载」，留意是否有编译或启动错误。仍有问题可以[提交 Issue](https://github.com/Error2148/tern-hover-focus/issues)，附上 Windows 和 Tern 版本、从哪个应用切过来，以及计算器测试中数字出现的位置。

**需要另装程序吗？会读取我的输入吗？**

仓库只提供源码。[窗口插件](window.luau)调用 64 位 Windows 自带的 .NET Framework 4.x 编译器，将[窗口助手](HoverFocus.cs)编译到 Tern 的插件数据目录。源码没变时直接复用，不需要另装 .NET SDK。关闭窗口或停用插件后，对应的助手会退出。按 [Tern 的卸载规则](https://docs.stencil.so/tern/guides/distribution.md#removing)，卸载后数据目录里的编译缓存会保留。

助手只根据鼠标位置、鼠标按键状态和窗口归属判断是否激活 Tern。不读取键盘输入、剪贴板或对话内容，不联网，不修改 Windows 全局设置，也不添加开机启动项。
