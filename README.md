\# 联机射击游戏 Demo



基于 Unity + Mirror + Node.js + MySQL 的完整联机射击游戏。



\## 技术栈

\- 客户端：Unity 2022.3 + Mirror

\- 认证服务器：Node.js + Express + JWT + bcrypt

\- 数据库：MySQL



\## 功能特点

\- \[x] 账号注册/登录（JWT认证）

\- \[x] 背包系统（云端存储，服务器权威）

\- \[x] 多人实时同步（状态同步）

\- \[x] 射击、丢枪、开镜

\- \[x] 小地图（基础版）

\- \[x] 聊天系统



\## 如何运行

1\. 启动 MySQL 数据库

2\. 启动认证服务器：`node server.js`

3\. 在 Unity 中打开项目，运行 `GameServer` 场景（作为服务器）

4\. 运行客户端场景，输入账号密码登录
## 性能优化

### 聊天 GC 优化

- **优化前**（字符串拼接）：每次发送消息产生约 **3.6 KB** 的 GC 分配。
- **优化后**（StringBuilder + 限制消息数量）：每次发送消息 GC 分配降至 **34 B**，减少约 **99%**。

| 优化前 | 优化后 |
|--------|--------|
| ![优化前](Docs/Images/chat_gc_before.png) | ![优化后](Docs/Images/chat_gc_after.png) |


\## 演示视频

（稍后补充）

