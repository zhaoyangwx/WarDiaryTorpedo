using System.ComponentModel;
using Torpedo.Core;

namespace Torpedo.Desktop;

internal sealed class DataEditor : Form
{
    private sealed class EditModel
    {
        [Category("船型"), DisplayName("船名")] public string Name { get; set; } = "";
        [Category("船型"), DisplayName("原版船体（0/1/2）")] public int Hull { get; set; }
        [Category("潜艇与武器"), DisplayName("参数"), TypeConverter(typeof(ExpandableObjectConverter))]
        public SubmarineParameters Parameters { get; set; } = new();
        [Category("自动瞄准"), DisplayName("前部鱼雷管数")] public int AutomaticFront { get; set; }
        [Category("自动瞄准"), DisplayName("尾部鱼雷管数")] public int AutomaticRear { get; set; }
        [Category("手动瞄准"), DisplayName("前部鱼雷管数")] public int ManualFront { get; set; }
        [Category("手动瞄准"), DisplayName("尾部鱼雷管数")] public int ManualRear { get; set; }
        [Category("当前出航状态"), DisplayName("前部已装填数")] public int FrontLoaded { get; set; }
        [Category("当前出航状态"), DisplayName("尾部已装填数")] public int RearLoaded { get; set; }
        [Category("当前出航状态"), DisplayName("当前耐久度")] public double Health { get; set; }
        [Category("当前出航状态"), DisplayName("无敌")] public bool GodMode { get; set; }
        [Category("当前出航状态"), DisplayName("地形可破坏")] public bool Terrain { get; set; }
    }
    public DataEditor(Simulation game, string defaultSave, bool? savedPauseState = null)
    {
        Icon = GameIcon.Value; Text = "船型与游戏数据编辑器"; AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new(760, 760); StartPosition = FormStartPosition.CenterParent;
        var selector = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 320 };
        var top = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(6) };
        top.Controls.Add(new Label { Text = "编辑船型", AutoSize = true, Margin = new Padding(3, 7, 3, 3) }); top.Controls.Add(selector);
        var grid = new PropertyGrid { Dock = DockStyle.Fill, HelpVisible = true, PropertySort = PropertySort.Categorized };
        var actions = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, Padding = new Padding(6) };
        Controls.Add(grid); Controls.Add(top); Controls.Add(actions);
        EditModel model = new(); string editingId = game.State.BoatId;
        void LoadModel()
        {
            if (selector.SelectedItem is not BoatProfile selected) return;
            editingId = selected.Id; var p = selected.Copy(); bool current = editingId == game.State.BoatId;
            model = new EditModel { Name = current ? game.PlayerName : p.Name, Hull = p.Hull,
                Parameters = current ? new BoatProfile { Parameters = game.State.Submarine }.Copy().Parameters : p.Parameters,
                AutomaticFront = current ? game.State.AutomaticTubes.Front : p.AutomaticTubes.Front,
                AutomaticRear = current ? game.State.AutomaticTubes.Rear : p.AutomaticTubes.Rear,
                ManualFront = current ? game.State.ManualTubes.Front : p.ManualTubes.Front,
                ManualRear = current ? game.State.ManualTubes.Rear : p.ManualTubes.Rear,
                FrontLoaded = current ? game.State.Ammunition : game.State.Realistic ? p.ManualTubes.Front : p.AutomaticTubes.Front,
                RearLoaded = current ? game.State.RearAmmunition : game.State.Realistic ? p.ManualTubes.Rear : p.AutomaticTubes.Rear,
                Health = current ? game.Player.Health : p.Parameters.MaximumHealth, GodMode = game.State.GodMode, Terrain = game.State.DestructibleTerrain };
            grid.SelectedObject = model;
        }
        void RefreshSelector(string id)
        {
            selector.Items.Clear(); selector.Items.AddRange(game.Boats.Profiles.Cast<object>().ToArray());
            selector.SelectedIndex = Math.Max(0, game.Boats.Profiles.FindIndex(p => p.Id == id));
        }
        selector.SelectedIndexChanged += (_, _) => LoadModel();
        RefreshSelector(editingId);
        BoatProfile Profile(string id) => new() { Id = id, Name = model.Name.Trim(), Hull = model.Hull, Parameters = model.Parameters,
            AutomaticTubes = new(model.AutomaticFront, model.AutomaticRear), ManualTubes = new(model.ManualFront, model.ManualRear) };
        void Apply()
        {
            grid.Focus(); grid.Refresh(); var profile = Profile(editingId);
            if (!profile.Valid()) throw new ArgumentException("请检查船名、船体、鱼雷管和参数范围。");
            bool current = editingId == game.State.BoatId;
            if (current)
            {
                var capacity = game.State.Realistic ? profile.ManualTubes : profile.AutomaticTubes;
                if (model.FrontLoaded < 0 || model.FrontLoaded > capacity.Front || model.RearLoaded < 0 || model.RearLoaded > capacity.Rear ||
                    !double.IsFinite(model.Health) || model.Health < 0 || model.Health > profile.Parameters.MaximumHealth)
                    throw new ArgumentException("装填数或当前耐久度超出船型范围。");
            }
            game.SaveBoatProfile(profile);
            if (current)
            {
                game.ApplyConfiguration(profile.Parameters, profile.AutomaticTubes, profile.ManualTubes, model.FrontLoaded, model.RearLoaded, model.Health);
                if (game.State.GodMode != model.GodMode) game.Execute(new(CommandKind.GodMode));
                game.State.DestructibleTerrain = model.Terrain;
            }
            RefreshSelector(editingId);
        }
        void Add(string label, Action action)
        {
            var button = new Button { Text = label, AutoSize = true, Height = 36 };
            button.Click += (_, _) => { try { action(); } catch (Exception ex) when (ex is IOException or ArgumentException or UnauthorizedAccessException) { MessageBox.Show(this, ex.Message, "编辑未完成"); } };
            actions.Controls.Add(button);
        }
        Add("保存船型", () => { Apply(); game.Tell("船型库已保存，下次启动保持不变。"); });
        Add("保存船型和航行", () =>
        {
            Apply(); bool paused = game.State.Paused;
            try { if (savedPauseState is bool resume) game.State.Paused = resume; game.Save(defaultSave); }
            finally { game.State.Paused = paused; }
            game.Tell("船型和当前航行已保存。");
        });
        Add("另存为新船", () =>
        {
            grid.Focus(); var profile = Profile("custom-" + Guid.NewGuid().ToString("N"));
            if (game.Boats.Profiles.Any(p => p.Name == profile.Name)) profile.Name += "（副本）";
            game.SaveBoatProfile(profile); RefreshSelector(profile.Id);
        });
        Add("删除新增船型", () =>
        {
            var profile = game.Boats.Profiles.First(p => p.Id == editingId);
            if (profile.Original) throw new ArgumentException("原版三种船型保留，仅可删除新增船型。");
            if (MessageBox.Show(this, "删除船型“" + profile.Name + "”？", "删除船型", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
            game.DeleteBoatProfile(editingId); RefreshSelector(game.State.BoatId);
        });
        Add("恢复原版参数", () =>
        {
            if (model.Hull is < 0 or > 2) throw new ArgumentException("原版船体应为 0、1 或 2。");
            var original = BoatLibrary.Create(game.Content).Profiles[model.Hull];
            model.Parameters = original.Parameters; model.AutomaticFront = original.AutomaticTubes.Front; model.AutomaticRear = original.AutomaticTubes.Rear;
            model.ManualFront = original.ManualTubes.Front; model.ManualRear = original.ManualTubes.Rear;
            model.FrontLoaded = game.State.Realistic ? model.ManualFront : model.AutomaticFront;
            model.RearLoaded = game.State.Realistic ? model.ManualRear : model.AutomaticRear;
            model.Health = model.Parameters.MaximumHealth; grid.Refresh();
        });
        Add("关闭", Close);
    }
}

