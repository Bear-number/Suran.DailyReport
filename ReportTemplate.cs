namespace Suran.DailyReport;

// 日报 HTML 模板：CSS 变量驱动 5 套主题，占位符由模块在生成时替换
public static class ReportTemplate
{
    public const string Html =
"""
<!DOCTYPE html>
<html lang="zh-CN">
<head>
<meta charset="UTF-8">
<style>
:root {
    --bg: #fdf6e3; --card: #fffdf7; --tint: #fbf0db; --primary: #e6a23c; --accent: #b8860b;
    --text: #5b4636; --soft: #7a6a55; --line: #f0e2c8; --strong: #8a5d00; --on-primary: #ffffff;
}
.theme-sakura { --bg:#fff0f5; --card:#fffafa; --tint:#ffeef3; --primary:#ff8fab; --accent:#e75480; --text:#6d4356; --soft:#9c5a70; --line:#ffd9e3; --strong:#b8305d; }
.theme-clover { --bg:#f0fff4; --card:#fafffa; --tint:#eefaf2; --primary:#6abe83; --accent:#2e8b57; --text:#2f4f3a; --soft:#567a60; --line:#d4ecd9; --strong:#1f6a3f; }
.theme-diamond { --bg:#2b2b2b; --card:#383838; --tint:#443e31; --primary:#d4af37; --accent:#ffd700; --text:#f0f0f0; --soft:#b0b0a0; --line:#4a4a4a; --strong:#ffd700; --on-primary:#2b2b2b; }
.theme-sky { --bg:#e8f4fd; --card:#f7fcff; --tint:#e1f0fd; --primary:#5db8ee; --accent:#1e90ff; --text:#2f5b7c; --soft:#43708e; --line:#d0e8fa; --strong:#145f9e; }
* { margin: 0; padding: 0; box-sizing: border-box; }
/* 这里不能再给 html 设背景：主题变量挂在 body 的 class 上，html 用 :root 的暖黄底色会把
   body 之外的整块画布染成暖黄（实测非暖黄主题时，body 右侧 40px 和文档下方都是暖黄）。
   不设的话浏览器会把 body 的背景 propagation 到画布，整张图就是主题色。 */
body {
    background: var(--bg); color: var(--text);
    font-family: "Microsoft YaHei", "PingFang SC", sans-serif;
    /* 整张图统一放大字号：改一处 zoom 比逐条 px 靠谱（不会漏掉哪个角落）。
       宽 610 × 1.18 ≈ 720，截图窗口仍是 760，横向不会溢出；行高、头像、间距一起跟着长。 */
    width: 610px; margin: 0 auto; padding: 24px 20px; zoom: 1.18;
}
.card {
    background: var(--card); border: 1px solid var(--line); border-radius: 18px;
    padding: 18px 20px; margin-bottom: 14px;
    box-shadow: 0 1px 2px rgba(0,0,0,.04), 0 8px 22px rgba(0,0,0,.05);
}
/* 顶部渐变条与头部底色的渐变都落在卡片内，不碰裁白逻辑（裁图只找横向均匀的空白行） */
.header { position: relative; overflow: hidden; text-align: center; padding: 28px 20px 22px;
    background: linear-gradient(180deg, var(--tint) 0%, var(--card) 70%); }
.header::before { content: ""; position: absolute; left: 0; right: 0; top: 0; height: 5px;
    background: linear-gradient(90deg, var(--primary), var(--accent)); }
.header .group-name { font-size: 26px; font-weight: 800; color: var(--accent); letter-spacing: 2px; }
.header .date-line { margin-top: 7px; font-size: 13px; color: var(--soft); letter-spacing: .6px; }
.header .stamp { width: 64px; height: 64px; border-radius: 50%; margin: 0 auto 12px; border: 3px solid var(--primary); object-fit: cover;
    box-shadow: 0 0 0 5px var(--card), 0 0 0 6px var(--line); }
.stats { display: flex; justify-content: space-between; }
.stat { flex: 1; text-align: center; }
.stat + .stat { border-left: 1px solid var(--line); }
.stat .num { font-size: 23px; font-weight: 800; color: var(--accent); line-height: 1.25; }
.stat .label { font-size: 11px; color: var(--soft); margin-top: 5px; letter-spacing: 1px; }
.section-title { display: flex; align-items: center; gap: 6px; font-size: 16px; font-weight: 800; color: var(--strong); margin-bottom: 12px; }
.section-title::after { content: ""; flex: 1; height: 1px; margin-left: 8px;
    background: linear-gradient(90deg, var(--line), transparent); }
/* 话题卡：标题和「由 X 引出」同一行，摘要与点评独占整行。
   摘要跟署名并排时会被压窄、换行难看，署名也会垂直居中插在摘要中间。 */
.topic { position: relative; display: block; margin-bottom: 16px; padding-left: 14px; }
.topic:last-child { margin-bottom: 2px; }
.topic::before { content: ""; position: absolute; left: 0; top: 3px; bottom: 3px; width: 3px; border-radius: 3px;
    background: linear-gradient(180deg, var(--primary), var(--accent)); opacity: .85; }
.topic-body { min-width: 0; text-align: left; }
.t-head { display: flex; align-items: center; gap: 8px; }
.t-head .t-name { flex: 0 1 auto; min-width: 0; font-size: 15px; font-weight: 700; line-height: 1.4; }
.t-initiator { display: flex; align-items: center; gap: 6px; margin-left: auto; flex-shrink: 0; }
.t-starter { padding: 2px 8px; border-radius: 999px; background: var(--tint); color: var(--strong); font-size: 11px; white-space: nowrap; }
.t-avatar, .ph.t-avatar { width: 24px; height: 24px; border-radius: 50%; object-fit: cover; flex-shrink: 0; }
.topic .t-sum { font-size: 12px; color: var(--soft); margin-top: 5px; line-height: 1.6; }
.t-cmt { display: flex; align-items: center; gap: 6px; font-size: 12px; line-height: 1.5; color: var(--text);
    background: var(--tint); border-radius: 9px; padding: 5px 9px; margin-top: 7px; }
.q-reason { display: flex; align-items: center; gap: 6px; font-size: 12px; color: var(--strong); margin-top: 5px; }
.t-cmt .c-face, .q-reason .c-face, .ph.c-face { width: 18px; height: 18px; border-radius: 50%; object-fit: cover; flex-shrink: 0; }
.ph.c-face { font-size: 10px; }
.quote { position: relative; display: flex; align-items: flex-start; gap: 10px; background: var(--tint); border-radius: 12px; padding: 11px 12px; margin-bottom: 9px; }
.quote:last-child { margin-bottom: 0; }
.quote.q-hot { box-shadow: inset 0 0 0 1px var(--primary); }
.q-avatar, .ph.q-avatar { width: 34px; height: 34px; border-radius: 50%; object-fit: cover; flex-shrink: 0; margin-top: 2px; }
.quote-body { flex: 1; min-width: 0; }
.quote .q-text { font-size: 14px; font-weight: 600; line-height: 1.55; }
/* 「今日最佳」固定在卡片右上角，正文给它让出位置 */
.q-best { position: absolute; top: 8px; right: 8px; padding: 2px 8px; border-radius: 999px;
    background: linear-gradient(120deg, var(--strong), var(--accent)); color: var(--on-primary); font-size: 10px; font-weight: 700; letter-spacing: 0; }
.q-hot .q-text { padding-right: 52px; }
/* 署名单独一行右对齐 */
.q-who { margin-top: 5px; text-align: right; font-size: 12px; color: var(--soft); }
.comment-row { display: flex; align-items: center; gap: 14px; }
.c-avatar, .ph.c-avatar { width: 76px; height: 76px; border-radius: 18px; object-fit: cover; flex-shrink: 0; border: 3px solid var(--primary);
    box-shadow: 0 4px 12px rgba(0,0,0,.08); }
.comment { font-size: 14px; line-height: 1.75; }
/* 锐评卡收尾，底色往主题色偏一点，和前面的白卡区分开 */
.card.comment-card { background: linear-gradient(160deg, var(--card) 0%, var(--tint) 100%); }
.ph { display: flex; align-items: center; justify-content: center; background: linear-gradient(135deg, var(--primary), var(--accent)); color: var(--on-primary); font-weight: 700; }
.ph.stamp { font-size: 26px; }
.user-row { display: flex; align-items: center; padding: 4px 0; }
.user-row + .user-row { border-top: 1px solid var(--line); }
.user-row .rank { width: 22px; height: 22px; flex-shrink: 0; display: flex; align-items: center; justify-content: center; margin-right: 8px;
    border-radius: 7px; font-size: 12px; font-weight: 800; color: var(--soft); }
.user-row .rank.top { background: var(--tint); color: var(--strong); }
.user-row img, .user-row .u-avatar { width: 34px; height: 34px; border-radius: 50%; margin-right: 10px; object-fit: cover; }
.user-row .u-name { font-size: 14px; font-weight: 600; }
.user-row .u-count { margin-left: auto; font-size: 13px; color: var(--soft); }
.footer { text-align: center; font-size: 11px; color: var(--soft); margin-top: 4px; letter-spacing: .5px; }
</style>
</head>
<body class="theme-__THEME__">
<div class="card header">
    __GROUP_AVATAR__
    <div class="group-name">__GROUP_NAME__ 群聊日报</div>
    <div class="date-line">__DATE_RANGE__ · __THEME_NAME__</div>
</div>
<div class="card">
    <div class="stats">
        <div class="stat"><div class="num">__TOTAL__</div><div class="label">消息总数</div></div>
        <div class="stat"><div class="num">__PARTICIPANTS__</div><div class="label">参与人数</div></div>
        <div class="stat"><div class="num">__ACTIVE_RANGE__</div><div class="label">最活跃时段</div></div>
    </div>
</div>
__TOPICS_CARD__
__USERS_CARD__
__QUOTES_CARD__
__COMMENT_CARD__
<div class="footer">Generated by Suran.DailyReport · 数据来自群聊记录</div>
</body>
</html>
""";
}
