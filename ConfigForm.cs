using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace MESFileProcessor
{
    public partial class ConfigForm : Form
    {
        private readonly TextBox stationName = new TextBox();
        private readonly TextBox workStation = new TextBox();
        private readonly TextBox operatorId = new TextBox();
        private readonly TextBox programFile = new TextBox();
        private readonly DataGridView rules = new DataGridView();

        public Config CurrentConfig { get; private set; }

        public ConfigForm(Config config)
        {
            CurrentConfig = new Config
            {
                MesUrl = config.MesUrl,
                LineName = config.LineName,
                StationId = config.StationId,
                NcCode = config.NcCode,
                ComponentNames = config.ComponentNames,
                StationName = config.StationName,
                WorkStation = config.WorkStation,
                OperatorId = config.OperatorId,
                ProgramFilePath = config.ProgramFilePath,
                ComponentRules = (config.ComponentRules ?? new List<ComponentRule>())
                    .Select(item => new ComponentRule { Name = item.Name, Prefix = item.Prefix, Length = item.Length }).ToList()
            };

            Text = "程序配置";
            ClientSize = new Size(620, 460);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            Font = new Font("微软雅黑", 9F);

            AddField("工站名称:", stationName, 20);
            AddField("工位:", workStation, 60);
            AddField("工号:", operatorId, 100);
            operatorId.ReadOnly = true;
            stationName.Text = CurrentConfig.StationName;
            workStation.Text = CurrentConfig.WorkStation;
            operatorId.Text = CurrentConfig.OperatorId;

            Controls.Add(new Label { Text = "组件规则校验（XML标签名 / 前缀 / 条码长度）", Location = new Point(20, 145), AutoSize = true });
            rules.Location = new Point(20, 172);
            rules.Size = new Size(480, 145);
            rules.AllowUserToAddRows = false;
            rules.AllowUserToDeleteRows = false;
            rules.RowHeadersVisible = false;
            rules.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            rules.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            rules.Columns.Add("name", "XML标签名");
            rules.Columns.Add("prefix", "条码前缀");
            rules.Columns.Add("length", "条码长度");
            foreach (ComponentRule item in CurrentConfig.ComponentRules)
                rules.Rows.Add(item.Name, item.Prefix, item.Length);
            Controls.Add(rules);
            var addRule = new Button { Text = "新增", Location = new Point(510, 172), Size = new Size(85, 30) };
            addRule.Click += (sender, args) =>
            {
                rules.EndEdit();
                int rowIndex = rules.Rows.Add();
                rules.CurrentCell = rules.Rows[rowIndex].Cells[0];
                rules.BeginEdit(true);
            };
            Controls.Add(addRule);
            var deleteRule = new Button { Text = "删除", Location = new Point(510, 212), Size = new Size(85, 30) };
            deleteRule.Click += (sender, args) =>
            {
                var selectedRows = rules.SelectedRows.Cast<DataGridViewRow>().ToList();
                if (selectedRows.Count == 0 && rules.CurrentRow != null)
                    selectedRows.Add(rules.CurrentRow);
                foreach (DataGridViewRow row in selectedRows)
                    rules.Rows.Remove(row);
            };
            Controls.Add(deleteRule);
            Controls.Add(new Label { Text = "示例：PCB1_BC | 2115 | 23；前缀区分大小写，长度按字符计算", Location = new Point(20, 321), Size = new Size(575, 25), ForeColor = Color.DimGray });

            Controls.Add(new Label { Text = "AOI程序文件:", Location = new Point(20, 360), Size = new Size(105, 25) });
            programFile.SetBounds(125, 356, 380, 26);
            programFile.ReadOnly = true;
            programFile.Text = CurrentConfig.ProgramFilePath;
            Controls.Add(programFile);
            var browse = new Button { Text = "浏览…", Location = new Point(515, 354), Size = new Size(80, 30) };
            browse.Click += (sender, args) =>
            {
                using (var dialog = new OpenFileDialog { Title = "选择AOI程序文件", CheckFileExists = true })
                    if (dialog.ShowDialog(this) == DialogResult.OK) programFile.Text = dialog.FileName;
            };
            Controls.Add(browse);

            var save = new Button { Text = "保存", Location = new Point(420, 410), Size = new Size(80, 30) };
            save.Click += SaveClick;
            Controls.Add(save);
            var cancel = new Button { Text = "取消", Location = new Point(515, 410), Size = new Size(80, 30), DialogResult = DialogResult.Cancel };
            Controls.Add(cancel);
            CancelButton = cancel;
        }

        private void AddField(string label, TextBox box, int top)
        {
            Controls.Add(new Label { Text = label, Location = new Point(20, top + 3), Size = new Size(105, 25) });
            box.SetBounds(125, top, 470, 26);
            Controls.Add(box);
        }

        private void SaveClick(object sender, EventArgs e)
        {
            rules.EndEdit();
            if (string.IsNullOrWhiteSpace(stationName.Text) || string.IsNullOrWhiteSpace(workStation.Text))
            {
                MessageBox.Show("请填写工站名称和工位");
                return;
            }
            if (!File.Exists(programFile.Text))
            {
                MessageBox.Show("请选择存在的AOI程序文件");
                return;
            }

            var entries = new List<ComponentRule>();
            foreach (DataGridViewRow row in rules.Rows)
            {
                if (row.IsNewRow) continue;
                string name = Convert.ToString(row.Cells[0].Value).Trim();
                string prefix = Convert.ToString(row.Cells[1].Value).Trim();
                int length;
                if (!name.EndsWith("_BC", StringComparison.OrdinalIgnoreCase) || prefix.Length == 0 ||
                    !int.TryParse(Convert.ToString(row.Cells[2].Value), out length) || length < prefix.Length || length < 1 ||
                    entries.Any(item => string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase)))
                {
                    MessageBox.Show("组件规则无效：标签名须以_BC结尾，前缀非空，长度为不小于前缀长度的正整数，标签名不可重复");
                    return;
                }
                entries.Add(new ComponentRule { Name = name, Prefix = prefix, Length = length });
            }
            if (entries.Count == 0)
            {
                MessageBox.Show("请至少添加一条组件规则");
                return;
            }
            CurrentConfig.StationName = stationName.Text.Trim();
            CurrentConfig.WorkStation = workStation.Text.Trim();
            CurrentConfig.ProgramFilePath = programFile.Text;
            CurrentConfig.ComponentRules = entries;
            ConfigManager.SaveConfig(CurrentConfig);
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
