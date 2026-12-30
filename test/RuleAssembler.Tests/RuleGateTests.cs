namespace RuleAssembler.Tests;

// 只用规则资源渲染。可选技能和设计资产缺席时，项目仍应能读到关键门控。
public sealed class RuleGateTests
{
    [Fact]
    public void 软件组合在文档和设计系统开关下均保留协作与界面门控()
    {
        var resources = new ResourceStore();
        var manifest = new ManifestLoader(resources).Load();
        var planner = new CompositionPlanner(manifest);
        var renderer = new RuleRenderer(resources);
        foreach (var sample in manifest.CompatibilityCases)
        {
            var form = sample.Selection["form"];
            if (form is "wechat" or "video" or "education" or "fiction" or "xiaohongshu-comic")
                continue;

            var plan = planner.Plan(new Selection { Dimensions = new(sample.Selection, StringComparer.Ordinal) });
            foreach (var doc in new[] { false, true })
            foreach (var design in new[] { false, true })
            {
                var features = FeatureSelection.Defaults(manifest, plan);
                if (!doc) features.Remove("doc");
                if (!design) features.Remove("design-system");
                var files = renderer.Plan(manifest, plan, features);
                var collaboration = Assert.Single(files, f => f.Output == "collaboration-AGENTS.md").Content;
                var root = Assert.Single(files, f => f.Output == "AGENTS.md").Content;
                Assert.Contains("先读 `collaboration-AGENTS.md`「任务管理」", root);
                Assert.Contains("在 `TASK.md` 登记或更新本任务", root);
                Assert.Contains("无匹配按规则执行", root);
                Assert.Contains("即使不提交也要检查", root);
                Assert.Contains("收尾时不得倒补", collaboration);
                Assert.Contains("区分模拟与真实环境", collaboration);
                Assert.Equal(features.Contains("doc"), collaboration.Contains("doc-AGENTS.md"));
                Assert.Contains("等待用户明确确认", collaboration);
                Assert.Contains("未获修复指令不落盘", collaboration);
                Assert.Contains("共享文件仅暂存本任务行", collaboration);
                Assert.Contains("证明无新增失败", collaboration);
                Assert.Contains("仅明确授权才推送", collaboration);

                if (sample.Selection.GetValueOrDefault("frontend") == "console" ||
                    form is not ("web" or "desktop" or "mobile" or "static" or "general" or "game"))
                    continue;

                var ui = Assert.Single(files, f => f.Output is "frontend-AGENTS.md" or "ui-AGENTS.md").Content;
                Assert.Equal(features.Contains("design-system"), ui.Contains("验收时核实资源路径存在"));
                var start = ui.IndexOf("### 原型设计与确认", StringComparison.Ordinal);
                Assert.True(start >= 0, sample.Profile);
                var prototype = ui[start..];
                Assert.Contains("确认前禁止实现本功能真实接入", prototype);
                Assert.Contains("用户本人明确回复确认", prototype);
                Assert.Contains("除用户明确授权自主评审外", prototype);
                Assert.Contains("经用户明确确认废弃", prototype);
                Assert.Contains(features.Contains("design-system") ? "视觉取值用 `design-system.yaml`" : "视觉取值用项目主题", prototype);

                // 游戏按自己的阶段验收，不能被通用视觉验收提前放行。
                if (form == "game") continue;
                Assert.Contains("发布产物不得包含假数据", prototype);
                var visual = prototype.IndexOf("### 视觉验收", StringComparison.Ordinal);
                Assert.True(visual >= 0, sample.Profile);
                var review = prototype[visual..];
                Assert.Contains("免逐页截图对比和用户终审", review);
                Assert.Contains("用户确认差异合理后才能更新基准", review);
                Assert.Contains("间距、颜色、字体，查代码", review);
                Assert.Contains("核心操作可仅用键盘", review);
                Assert.Contains("用户终审通过方可进入业务开发", review);
            }
        }
    }
}
