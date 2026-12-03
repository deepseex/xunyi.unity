# 寻遗 · 一键推送到 GitHub

本机尚未安装 Git。请先在任意一个终端里完成一次安装，然后执行下面的命令即可把本次改动推送到
`https://github.com/deepseex/xunyi-new`。

## 1. 安装 Git（二选一）

```powershell
# 方式 A：winget（Windows 10/11 自带）
winget install --id Git.Git -e --source winget

# 方式 B：直接下载安装包
# https://git-scm.com/download/win  → 一路默认下一步
```

安装完成后**重开一个终端**，确认：

```powershell
git --version
```

## 2. 配置身份（只需一次）

```powershell
git config --global user.name  "deepseex"
git config --global user.email "你的GitHub邮箱"
```

## 3. 推送本次改动

```powershell
cd E:\UNITY\xunyi

git init
git branch -M main

# 先确认 Library/ Temp/ 没有被加入（.gitignore 已排除）
git add -A
git status --short

git commit -m "feat(xunyi): 大雁塔零穿模重构 + 四关水墨后处理 + 折纸/摆渡/升降/借景四机制 + 手机端比例与国风美术升级"

# 关联远程（仓库已存在时用这条）
git remote add origin https://github.com/deepseex/xunyi-new.git

# 若远程已有提交，改用：
# git pull --rebase origin main

git push -u origin main
```

推送成功后，终端会打印本次提交哈希；也可以随时用下面命令查看：

```powershell
git rev-parse HEAD
git log -1 --stat
```

## 4. 备注

- 首次 `push` 会要求登录 GitHub（浏览器授权或 Personal Access Token，Token 需勾选 `repo` 权限）。
- `Library/` 体积很大且是 Unity 自动生成，已被忽略；克隆后重新打开工程会自动重建。
- 如果仓库默认分支不是 `main`，把上面的 `main` 换成实际分支名即可。
