import { build, normalizePath } from './frontend/node_modules/vite/dist/node/index.js';
import path from 'node:path';

const root = normalizePath(path.resolve('frontend'));
const entry = root + '/verify.tsx';
const mock = root + '/virtual-api.ts';

await build({
  root,
  plugins: [{
    name: 'companion-probe',
    enforce: 'pre',
    transform(source, id) {
      if (id.endsWith('/pages/tasks/agenda.tsx')) {
        return source.replaceAll('"@/api/daily.api"', '"fake-companion-api"')
          .replaceAll('"@/api"', '"fake-companion-api"');
      }
    },
    resolveId(id) {
      if (id === entry) return entry;
      if (['fake-companion-api', '@/api', '@/api/daily.api'].includes(id)
          || id.endsWith('/src/api') || id.endsWith('/src/api/daily.api')) return mock;
    },
    load(id) {
      if (id === entry) return `
        import { createRoot } from 'react-dom/client';
        import { Agenda } from './src/pages/tasks/agenda';
        import './src/styles/globals.css';
        createRoot(document.getElementById('root')).render(<Agenda/>);`;
      if (id === mock) return `
        export const dailyApi = {
          appointments() {
            if (window.mode === 'pending') return new Promise(() => {});
            if (window.mode === 'fail') return Promise.reject(Error('测试失败'));
            return Promise.resolve([]);
          }
        };
        export const companionApi = { getPushSettings: async () => ({ timeZoneId: 'Asia/Shanghai' }) };`;
    },
  }],
  build: {
    outDir: path.resolve(process.argv[2] || 'artifacts/probe/check'),
    emptyOutDir: false,
    rollupOptions: {
      input: entry,
      output: { entryFileNames: 'probe.js', assetFileNames: '[name].[ext]' },
    },
  },
});
