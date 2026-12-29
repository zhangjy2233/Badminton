# Windows 主包

按用户要求，每次修改游戏后直接在本工程重建 Windows x64 主包，覆盖项目同级的 `羽毛球_Windows\Badminton.exe` 和配套文件。不要新建工程副本或另存版本目录。

使用与 ProjectSettings/ProjectVersion.txt 匹配的团结引擎，调用编辑器菜单 `Badminton/Build Windows x64` 或批处理入口 `-executeMethod BadmintonWindowsBuild.Run`。若运行了带 `-verifyTutorial` 的教学测试，交付前须去掉这个参数再次构建到同一路径，确认构建成功并验证启动。
