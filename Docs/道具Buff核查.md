# 羽毛球道具 Buff 核查

> 这是同步前的历史记录。当前版本的独立道具栏、升级规则、效果数值和触发条件见[49 个效果与 16 个触发器](道具效果与触发器.md)。

核查范围为工程根目录的 `羽毛球.apk`、当前 `Assets/Badminton` 和同级 Windows 主包中的 `data.tj3d`、`Managed/Assembly-CSharp.dll`。读取了 APK 内置的 Addressables 主资源包、场景包和中英文本表。未运行对局，未核对线上下发配置，也未改动游戏或重建主包。

**34 件道具和 34 张战斗图标齐全。主要缺口是原版脚本、卡片 UI 组件、文本表内容和独立升级流程。** Windows 实际用的是工程重写的三槽系统，可通过换装触发。原版数据资产单独拖进场景无法恢复整套功能。

## 玩家如何获得加成

1. 主界面打开衣橱，选择球拍、头饰、背饰。点卡片是试穿，购买或装备成功才会写入存档。球拍带拍线，头饰带饮料，背饰带球鞋。每槽同时一件，换同槽装备会替换效果。头饰和背饰可卸下。
2. [装备注册表](../Assets/Badminton/Resources/OriginalBattleUIRegistry.asset) 的 `linkedGadgetId` 负责绑定。[换装界面](../Assets/Badminton/Scripts/UI/OriginalWardrobeUIController.cs) 的 `OnPrimaryActionClicked` 调用 [SaveManager](../Assets/Badminton/Scripts/Progression/SaveManager.cs) 保存道具 ID。初始为经典蓝拍配新手拍线，其余两槽为空。
3. [MatchController](../Assets/Badminton/Scripts/Battle/MatchController.cs) 通过 `ApplySavedPlayerProfile` 加载玩家装备。对手另读 [StageProgressionCatalog](../Assets/Badminton/Scripts/Progression/StageProgressionCatalog.cs) 的关卡配置。双方共用 [GadgetRuntimeSystem](../Assets/Badminton/Scripts/Battle/GadgetRuntimeSystem.cs)，分别在开赛、每分开始、击球、得失分、场上计时和结算时处理。
4. [GadgetCatalog](../Assets/Badminton/Scripts/Core/GadgetCatalog.cs) 用代码内的曲线计算数值。三个槽共享一个存档等级，默认 Lv.5，各道具按自身最低等级至 Lv.13 取值。四维加减先合并，再由 [PlayerStatsProfile](../Assets/Badminton/Scripts/Core/PlayerStatsProfile.cs) 取整并限制到 0～45。移速、飞扑时间、耗能和金币各有独立计算。调试面板改的是当前对战配置。
5. 例如，活力运动镜对应浓缩咖啡，默认 Lv.5 在比赛有效计时的前 12 秒给四项各加 4。天使之翼对应飞翼信使鞋，默认 Lv.5 在前 3 分加 5 敏捷。两件同时装备，在两个条件都成立时合计加 9 敏捷。

## 资源同步结果

| 对象 | 核对结果 | 影响 |
|---|---|---|
| [道具配置](../Assets/Badminton/Data/Catalog/GadgetModuleSettings.asset) | 从 APK 的 AllGadgets 逐条跟到 34 个道具、34 个升级项、34 个产品、49 个效果、16 个触发器（含嵌套）、18 个标签，工程均有对应文件，关联名称匹配 | 加上模块设置共 186 个资产，原脚本引用指向同一 GUID `cdfd3115acde751d9e95c22e85a06968`，工程和本地包中未解析到对应脚本。APK 中的类属于 `Smash.Scripts`。工程另写了运行逻辑 |
| [数值与升级配置](../Assets/Badminton/Data/Text/remote_config.json) | APK 两份配置与工程两份 JSON 的道具数值表、升级费用和功能解锁表一致。原版按区域 3 解锁，按品质消耗卡片和金币，例如普通道具首档需 2 张卡和 500 金币 | 当前主流程通过衣橱购买外观获得效果，未找到逐件收卡、扣费强化和独立等级存档。改 JSON 不会自动改战斗数值 |
| [道具页](../Assets/Badminton/Prefabs/UI/Home/Cadre_Gadgets_Stats.prefab)、[大小卡片](../Assets/Badminton/Prefabs/UI/Common)、属性行和弹窗 | 34 张大卡、34 张小卡全部能沿产品引用找到。APK 每张大卡都有 GadgetItemUI，每张小卡都有 GadgetMiniCardUI。工程这 68 张卡、道具页、Gear effect、5 个标签、两份 GadgetPopupCanvas 共 77 个预制体中均未找到 MonoBehaviour 组件块 | 保留了层级、动画等，但缺少原有 Image、文本、按钮和道具控制脚本的组件绑定。APK 道具页的 GadgetsScreen、GadgetScreenUI 和 GadgetEquippedRack 也需重接。当前入口使用自制衣橱和 HUD |
| [本地化](../Assets/Badminton/Data/Localization) | APK 的 Main Shared Data 有 1418 个键，其中 45 个以 `gadget_` 开头，Main_zh 有 1415 条文本。工程共享表与中英文表只剩对象头，无原表数据 | 目前中文名和说明来自 C#。如补表应检查原文，部分原始效果字段本身为 `#VALUE!` |
| [战斗图标](../Assets/Badminton/Resources/GadgetIcons) | 34 张 PNG 均可解码，文件内容互不重复。Windows 包的资源路径、Texture2D 与程序集 ID 都覆盖 34 项 | 深渊拍线的产品 image 字段在 APK 中也是空的，小卡、大卡和工程战斗图标均存在 |
| [音效](../Assets/Badminton/Audio/SFX)与[动画](../Assets/Badminton/Art/Animations) | APK 和工程都有 `SFX_UI_GadgetActivation`、`SFX_UI_GadgetUpgrade`、`GadgetDeactivatedController`、`GadgetDeactivatedShow`，Windows 资源清单未见这两条音效及禁用动画、控制器 | 文件已导入，当前版本没有沿原版效果链打包。另有 Corner star appear、Corner star appear_0、DisabledButton 的旧动画脚本绑定未解析 |
| [装备映射](../Assets/Badminton/Resources/OriginalBattleUIRegistry.asset) | 50 把球拍、45 个头饰、18 件背饰的预制体和图标引用都能定位。113 条装备与道具绑定和 Windows 注册表一致。34 种效果中有 28 种被多个外观共用 | [BattleHUDController](../Assets/Badminton/Scripts/UI/BattleHUDController.cs) 优先按道具 ID 取首个匹配的装备图标，可能与实际穿戴不同。[GadgetFeedbackUI](../Assets/Badminton/Scripts/UI/GadgetFeedbackUI.cs) 飘字使用道具 PNG |

## 会影响玩法的差异

| 道具 | APK 内置证据 | 工程实际逻辑 |
|---|---|---|
| 大叔特酿 | DrinkUnceBrewEffect 配置了四个属性各自的正、负结果，中英说明均写每分随机一项 | `RollUncleBrew` 固定 75% 正面、25% 负面，`ComputeForSide` 将同一个值同时加给四项。Lv.5 单次为 ±5.5 |
| 飞翼信使鞋 | 数值表 Lv.12 的敏捷为 +8 | GadgetCatalog.cs 第 115 行为 +7.5，Windows 程序集也包含这条 +7.5 曲线。最终属性取整可能掩盖差异 |
| 智者拍线 | StringsWiseTriggerDecoratorPointWonDropShot 为赢分触发器附加落点范围 0～2 的判断 | `OnPointEnded` 检查获胜方最后一击是否属于三种吊球类型，没有同样的落点判断 |

逐行比对 APK 的 79 条数值曲线，77 条在 C# 有同名曲线，其中 76 条完全一致，1 条仅上表信使鞋 Lv.12 不同。余下两条是大叔特酿的正负概率，当前写成常量。空白等级按 0 比较，34 个最低可用等级均与包内品质配置一致。剧毒药水虽有 technique 数值行，APK 的 DrinkPoisonEffect 只绑定禁用分数，未将这行判作漏加技术。

**需实机复核。** 黑洞拍线原文按每次干扰判定，工程开赛只抽一次，结果沿用整场。平衡牛奶原文涉及自身最低和最高属性，工程补齐相对对手差距最大的一项。海洋鞋原文写低体力，触发器名称却为 HighEnergy，工程按体力大于等于阈值处理。圣火拍线原文写超级扣杀，工程按 Smash 标记处理。原包文本和配置可能有冲突，以上不直接判为原版运行错误。

## 34 件道具与 113 件外观

下表按当前工程代码计算。以新存档共享 Lv.5 为例，传说道具按最低 Lv.8 显示。数值为写入角色四维取整之前的值。APK 名称用于交叉检索。

### 球拍 → 拍线

| 工程名与 ID | APK 名称 | 默认效果 | 可装备外观 |
|---|---|---|---|
| 新手拍线 <br>`strings_rookie` | 新手线 | Lv.5 被动，力量等级 +3 | 经典蓝拍、电锯狂拍、暗夜猫头鹰·豪华、二月赛季拍、图灵矩阵拍 |
| 训练拍线 <br>`strings_training` | 训练线 | Lv.5 被动，技术等级 +4 | 竞技技术拍、阿西莫机甲拍、暗夜猫头鹰、一月赛季拍、华生侦探拍 |
| 智者拍线 <br>`strings_wise` | 智者之线 | Lv.5 被动，技术 +4.5。用吊球得分叠加力量 +1.4（最多 3 层） | 精准狙击拍、坏坏兔拍、起源经典拍、七月赛季拍、清风折扇拍 |
| 狂暴拍线 <br>`strings_hothead` | 火焰线 | Lv.5 代价换力，力量 +6，但自身技术 -7 | 暴躁平底锅、糖果甜心拍、萌爪拍、六月赛季拍、风暴权杖拍 |
| 沉铅拍线(削弱) <br>`strings_lead` | 普朗布 | Lv.5 干扰，削弱对手敏捷 -2.5 | 毁灭引擎拍、脆皮翻转拍、灵能漩涡拍、三月赛季拍、奶奶平底板 |
| 王者拍线 <br>`strings_king` | 国王的弦乐 | Lv.5 被动，敏捷/耐力/力量/技术 全属性 +1.5 | 暗夜胡狼拍、赛博密码拍、死神火花拍、五月赛季拍、太空游侠拍 |
| 深渊拍线 <br>`strings_abyss` | 深渊线 | Lv.5 被动，力量 +5。每丢1分叠加敏捷 +1（最多 4 层） | 深渊恶魔拍、神龙冲击拍、螺旋桨拍、十一月赛季拍 |
| 天界拍线 <br>`strings_celestial` | 天界线 | Lv.5 被动，力量 +3、技术 +6。Perfect/Super 击球耗体降低 40% | 天界之门拍、暴躁摇滚拍、海洋守护拍、十月赛季拍 |
| 小丑拍线(削弱) <br>`strings_jester` | 小丑 | Lv.5 干扰，削弱对手技术 -4.5 | 捣蛋熊猫拍、灵狐拍、四月赛季拍、九月赛季拍 |
| 圣火拍线 <br>`strings_sacred` | 神圣之火 | Lv.8 被动，力量 +4、技术 +5。每次扣杀削弱对手敏捷 -1（最多 3 层） | 圣火纳米拍、萌鸡啄拍、八月赛季拍、春日飞鸟拍 |
| 黑洞拍线 <br>`strings_blackhole` | 黑洞 | Lv.8 被动，力量 +6。开赛抽取一次，有 20% 概率整场免疫干扰 | 星陨黑洞拍、招财猫拍、十二月赛季拍、平流层重杀拍 |

### 头饰 → 饮料

| 工程名与 ID | APK 名称 | 默认效果 | 可装备外观 |
|---|---|---|---|
| 浓缩咖啡 <br>`drink_coffee` | 强击咖啡 | Lv.5 开局前 12 秒内，全属性 +4 | 活力运动镜、湛蓝灵能光环、烈焰红框镜、特警防暴面罩 |
| 活力果汁 <br>`drink_juicy` | Smash 能量饮 | Lv.5 被动，飞扑救球硬直缩短 0.28 秒 | 像素潮镜、圣洁天使光环、老奶奶圆镜、吐舌搞怪面具 |
| 平衡牛奶 <br>`drink_milk` | 牛奶 | Lv.5 开局前 2 分内，将与对手差距最大的一项落后属性补到对手水平 | 平衡潜水面罩、翡翠桂冠、商务精英镜、霓虹黑客面罩 |
| 大叔特酿 <br>`drink_uncle` | 叔叔茶 | Lv.5 每回合随机，75% 概率全属性 +5.5，25% 概率全属性 -5.5 | 律动耳麦、热带潜水面罩、悬浮幸运金币、莫里亚蒂面具、敏浩学霸镜 |
| 四叶草饮 <br>`drink_clover` | 幸运射击 | Lv.5 赛后收益，胜利结算金币 +8%，与服饰图鉴加成相加 | 幸运金桂冠、酷黑墨镜、暗黑骑士盔、彩弹战术面罩、星耀仲裁镜 |
| 暴躁汽水 <br>`drink_soda` | 热血汽水 | Lv.5 开局敏捷/力量各 -5。每赢1分叠加敏捷/力量 +2（最多 7 层） | 炽焰光环、复古茶色镜、黄金战盔、骷髅面具、狙击战术镜 |
| 魅惑药水(削弱) <br>`drink_love` | 爱之秘药 | Lv.5 干扰，削弱对手力量 -4 | 魅惑狐面、疾风运动绿镜、暗夜忍者面罩、威尼斯假面 |
| 熊力药水(削弱) <br>`drink_bear` | 熊爆弹 | Lv.5 干扰，削弱对手耐力 -4.5 | 恶魔双角、清新绿框镜、幻影忍面、女武神羽盔 |
| 都会特调 <br>`drink_cosmopolitan` | 大都会 | Lv.5 被动，全属性 +0.25。自身所有削弱类道具效果增幅 +20% | 龙裔战盔、海洋蓝框镜、蔚蓝防护面具 |
| 王者奶昔 <br>`drink_smoothie` | 王者奶昔 | Lv.8 被动，全属性 +3。开局前 15 秒削弱对手全属性 -4 | 王者星冠、深海蓝墨镜、飞行员护目面罩、科技客服耳麦 |
| 剧毒药水(禁用) <br>`drink_poison` | 毒 | Lv.8 干扰，开局前 3 分禁用对手 1 件随机道具 | 毒雾防毒面具、闪耀金框镜、哥特花纹面具 |

### 背饰 → 球鞋

| 工程名与 ID | APK 名称 | 默认效果 | 可装备外观 |
|---|---|---|---|
| 新手鞋 <br>`shoes_rookie` | 新手鞋 | Lv.5 被动，直接提升移动速度 +0.18 m/s | 蓝焰运动包、赤焰运动包 |
| 训练鞋 <br>`shoes_training` | 训练鞋 | Lv.5 被动，耐力等级 +3 | 萌趣熊猫包、神圣圣棺 |
| 杂技鞋 <br>`shoes_acrobat` | 轻功鞋 | Lv.5 被动，耐力 +3.6。飞扑或前场击球叠加敏捷 +1.3（最多 3 层） | 灵巧泰迪包、学院书包 |
| 飞翼信使鞋 <br>`shoes_messenger` | 速递鞋 | Lv.5 开局前 3 分内，敏捷等级 +5 | 天使之翼 |
| 灵动鞋 <br>`shoes_flex` | 黑色弹性 | Lv.5 被动，敏捷 +2.5，耐力 +2.5 | 苍穹守护翼、火烈鸟泳圈 |
| 王者鞋 <br>`shoes_king` | 国王鞋 | Lv.5 被动，敏捷/耐力/力量/技术 全属性 +1.5 | 街潮兔耳包 |
| 宇宙鞋 <br>`shoes_cosmic` | 星辰鞋 | Lv.5 被动，敏捷 +5、耐力 +5。每赢1分叠加技术 +1（最多 3 层） | 疾风双刀、K2战术无人机 |
| 烈焰鞋 <br>`shoes_flame` | 火焰 | Lv.5 代价换速，敏捷 +6，但自身耐力 -6 | 烈焰恶魔翼 |
| 海洋鞋 <br>`shoes_oceanic` | 潮汐鞋 | Lv.5 被动，敏捷 +6。体力达到或超过 25% 时额外力量 +4 | 深海氧气瓶、小黄鸭泳圈 |
| 高跟鞋(削弱) <br>`shoes_high_heels` | 高跟鞋 | Lv.5 干扰，削弱对手敏捷 -2、技术 -2 | 干扰灭火器 |
| 泰坦鞋 <br>`shoes_tahtan` | 冲绳凉鞋 | Lv.8 被动，敏捷 +5、耐力 +5。飞扑或前场击球时有 50% 概率削弱对手力量 -1.5（最多 3 层） | 泰坦战盾 |
| 轮滑鞋 <br>`shoes_rollers` | Rollers | Lv.8 被动，耐力 +8。手动点击跑位体力消耗降低 50% | 蒸汽朋克翼 |

## 修改时从哪里入手

- 调整已有道具，改 [GadgetCatalog.cs](../Assets/Badminton/Scripts/Core/GadgetCatalog.cs) 的数值、最低等级和文案，调整触发条件与叠层则改 [GadgetRuntimeSystem.cs](../Assets/Badminton/Scripts/Battle/GadgetRuntimeSystem.cs)。
- 给已有外观换效果，在注册表修改同槽的 linkedGadgetId。旧存档分别保存装备和道具 ID，验证时需重新装备或迁移存档。
- 新增一种效果，需要同时补定义、运行分支、同名图标和装备绑定。用调试面板分别给我方和 AI 配置，检查开赛、触发、到期、换装、结算与重开。
- 如需恢复 APK 的独立养成界面，先恢复卡片 UI、道具文本和逐件等级存档，再接升级费用、音效和禁用反馈。当前已有的 34 张战斗图标无需重复导入。
