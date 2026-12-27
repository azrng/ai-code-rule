const fs = require('node:fs');
const path = require('node:path');

function escapeHtml(value) {
    const entities = { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' };
    return String(value).replace(/[&<>"']/g, c => entities[c]);
}

function card(item, id) {
    for (const field of ['title', 'source', 'summary', 'time', 'url']) {
        if (typeof item?.[field] !== 'string' || !item[field].trim())
            throw new Error(`第 ${id} 条缺少 ${field}`);
    }
    const link = new URL(item.url);
    if (!['https:', 'http:'].includes(link.protocol) || link.username || link.password)
        throw new Error(`第 ${id} 条需要公开的 HTTP 或 HTTPS 链接`);
    const url = escapeHtml(link.href);
    const source = escapeHtml(item.source);
    const time = escapeHtml(item.time);
    return `<article class="news-card" data-news-id="${id}" data-news-url="${url}"
        data-news-source="${source}" data-news-time="${time}">
        <small>${source} · ${time}</small><h3 class="news-title">${escapeHtml(item.title)}</h3>
        <p class="news-summary">${escapeHtml(item.summary)}</p>
        <div class="news-actions"><a href="${url}" target="_blank" rel="noopener noreferrer">阅读原文</a></div>
    </article>`;
}

function generateNewsHtml(topicName, newsData, withCategories = false) {
    if (!Array.isArray(newsData) || !newsData.length) throw new Error('需要非空新闻数组');
    const groups = new Map();
    newsData.forEach((item, index) => {
        const name = withCategories ? item?.category || '其他' : '';
        if (!groups.has(name)) groups.set(name, []);
        groups.get(name).push(card(item, index + 1));
    });
    const sections = Array.from(groups, ([name, items]) =>
        (name ? `<h2>${escapeHtml(name)}</h2>` : '') + items.join('\n'));
    const title = escapeHtml(topicName);
    const html = `<!doctype html>
<html lang="zh-CN"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>${title}</title><style>
body{margin:auto;max-width:760px;padding:24px;font:16px/1.7 system-ui,sans-serif;color:#203136;overflow-wrap:anywhere}
h1{border-bottom:3px solid;padding-bottom:16px}h2{font-size:17px;color:#12685e}
h3{margin:4px 0;font-size:21px}article{padding:20px 0;border-bottom:1px solid #ccd8d8}
a,button{color:#12685e}button{font:inherit;margin-left:14px}small{color:#526667}
</style></head><body><main><h1>${title}</h1>${sections.join('\n')}</main></body></html>`;
    const root = path.join(process.env.NEWS_WORK_DIR || process.cwd(), 'news-summary');
    fs.mkdirSync(root, { recursive: true });
    const stamp = new Date().toISOString().replace(/[:.]/g, '-');
    const queryDir = fs.mkdtempSync(path.join(root, stamp + '_'));
    const htmlPath = path.join(queryDir, 'summary.html');
    fs.writeFileSync(htmlPath, html, 'utf8');
    return { htmlPath, queryDir, dirName: path.basename(queryDir) };
}

if (require.main === module) {
    try {
        const [, , topic, file] = process.argv;
        if (!topic || !file) throw new Error('请提供主题和新闻 JSON 文件');
        const items = JSON.parse(fs.readFileSync(file, 'utf8').replace(/^\uFEFF/, ''));
        console.log(generateNewsHtml(topic, items, items.some(x => x?.category)).htmlPath);
    } catch (error) {
        console.error(error.message);
        process.exitCode = 1;
    }
}

module.exports = { generateNewsHtml };
