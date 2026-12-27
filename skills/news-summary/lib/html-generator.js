const fs = require('node:fs');
const path = require('node:path');
const generator = require('./generator');

// 保留旧的文件参数入口，静态页面统一使用同一份模板。
function generateNewsHtml({ topic, topicName, dataFile, withCategories = false }) {
    const file = path.join(__dirname, 'output', 'data', dataFile);
    const items = JSON.parse(fs.readFileSync(file, 'utf8'));
    return generator.generateNewsHtml(topicName || topic, items, withCategories).htmlPath;
}

module.exports = { generateNewsHtml };
