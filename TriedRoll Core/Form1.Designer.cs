namespace TriedRoll_Core
{
    partial class Form1
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            richTextBox1 = new RichTextBox();
            txtTakeProfit = new TextBox();
            txtStopLoss = new TextBox();
            label1 = new Label();
            label2 = new Label();
            btnStart = new Button();
            btnStop = new Button();
            dgvLogs = new DataGridView();
            btnLogin = new Button();
            label3 = new Label();
            txtHWM = new TextBox();
            label4 = new Label();
            txtDrawdown = new TextBox();
            label5 = new Label();
            txtRisk = new TextBox();
            btnSetHWM = new Button();
            cmbSites = new ComboBox();
            lblDD0 = new Label();
            lblDD1 = new Label();
            lblDD2 = new Label();
            txtLimit = new TextBox();
            lblLimit = new Label();
            txtResult = new TextBox();
            button3 = new Button();
            label_l = new Label();
            label_m = new Label();
            label_h = new Label();
            label_VP = new Label();
            labelL = new Label();
            labelR = new Label();
            txtEdgeLimit = new TextBox();
            txtRiskLimit = new TextBox();
            rbDice = new RadioButton();
            rbUltimate = new RadioButton();
            groupBox1 = new GroupBox();
            button1 = new Button();
            lblMOM = new Label();
            lblScore = new Label();
            ((System.ComponentModel.ISupportInitialize)dgvLogs).BeginInit();
            groupBox1.SuspendLayout();
            SuspendLayout();
            // 
            // richTextBox1
            // 
            richTextBox1.Location = new Point(1375, 78);
            richTextBox1.Name = "richTextBox1";
            richTextBox1.Size = new Size(172, 499);
            richTextBox1.TabIndex = 1;
            richTextBox1.Text = "";
            // 
            // txtTakeProfit
            // 
            txtTakeProfit.Location = new Point(12, 184);
            txtTakeProfit.Name = "txtTakeProfit";
            txtTakeProfit.Size = new Size(100, 23);
            txtTakeProfit.TabIndex = 3;
            txtTakeProfit.Text = "1.5";
            // 
            // txtStopLoss
            // 
            txtStopLoss.Location = new Point(12, 239);
            txtStopLoss.Name = "txtStopLoss";
            txtStopLoss.Size = new Size(100, 23);
            txtStopLoss.TabIndex = 4;
            txtStopLoss.Text = "0.5";
            // 
            // label1
            // 
            label1.AutoSize = true;
            label1.Location = new Point(12, 166);
            label1.Name = "label1";
            label1.Size = new Size(31, 15);
            label1.TabIndex = 5;
            label1.Text = "利確";
            // 
            // label2
            // 
            label2.AutoSize = true;
            label2.Location = new Point(12, 221);
            label2.Name = "label2";
            label2.Size = new Size(39, 15);
            label2.TabIndex = 6;
            label2.Text = "損切り";
            // 
            // btnStart
            // 
            btnStart.Location = new Point(12, 458);
            btnStart.Name = "btnStart";
            btnStart.Size = new Size(69, 29);
            btnStart.TabIndex = 7;
            btnStart.Text = "Start";
            btnStart.UseVisualStyleBackColor = true;
            btnStart.Click += btnStart_Click;
            // 
            // btnStop
            // 
            btnStop.Location = new Point(12, 493);
            btnStop.Name = "btnStop";
            btnStop.Size = new Size(69, 29);
            btnStop.TabIndex = 8;
            btnStop.Text = "Stop";
            btnStop.UseVisualStyleBackColor = true;
            btnStop.Click += btnStop_Click;
            // 
            // dgvLogs
            // 
            dgvLogs.AllowUserToAddRows = false;
            dgvLogs.AllowUserToDeleteRows = false;
            dgvLogs.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dgvLogs.Location = new Point(137, 89);
            dgvLogs.Name = "dgvLogs";
            dgvLogs.ReadOnly = true;
            dgvLogs.Size = new Size(1216, 488);
            dgvLogs.TabIndex = 9;
            // 
            // btnLogin
            // 
            btnLogin.Location = new Point(12, 43);
            btnLogin.Name = "btnLogin";
            btnLogin.Size = new Size(110, 25);
            btnLogin.TabIndex = 11;
            btnLogin.Text = "起動ログイン";
            btnLogin.UseVisualStyleBackColor = true;
            btnLogin.Click += btnLogin_Click;
            // 
            // label3
            // 
            label3.AutoSize = true;
            label3.Location = new Point(12, 282);
            label3.Name = "label3";
            label3.Size = new Size(93, 15);
            label3.TabIndex = 19;
            label3.Text = "ハイウォーターマーク";
            // 
            // txtHWM
            // 
            txtHWM.Location = new Point(12, 300);
            txtHWM.Name = "txtHWM";
            txtHWM.Size = new Size(100, 23);
            txtHWM.TabIndex = 18;
            txtHWM.Text = "***";
            // 
            // label4
            // 
            label4.AutoSize = true;
            label4.Location = new Point(12, 355);
            label4.Name = "label4";
            label4.Size = new Size(59, 15);
            label4.TabIndex = 21;
            label4.Text = "ドローダウン";
            // 
            // txtDrawdown
            // 
            txtDrawdown.Location = new Point(12, 373);
            txtDrawdown.Name = "txtDrawdown";
            txtDrawdown.Size = new Size(100, 23);
            txtDrawdown.TabIndex = 20;
            txtDrawdown.Text = "***";
            // 
            // label5
            // 
            label5.AutoSize = true;
            label5.Location = new Point(12, 409);
            label5.Name = "label5";
            label5.Size = new Size(86, 15);
            label5.TabIndex = 23;
            label5.Text = "リスクインデックス";
            // 
            // txtRisk
            // 
            txtRisk.Location = new Point(12, 429);
            txtRisk.Name = "txtRisk";
            txtRisk.Size = new Size(100, 23);
            txtRisk.TabIndex = 22;
            txtRisk.Text = "***";
            // 
            // btnSetHWM
            // 
            btnSetHWM.Location = new Point(71, 329);
            btnSetHWM.Name = "btnSetHWM";
            btnSetHWM.Size = new Size(51, 23);
            btnSetHWM.TabIndex = 24;
            btnSetHWM.Text = "SetHWM";
            btnSetHWM.UseVisualStyleBackColor = true;
            btnSetHWM.Click += btnSetHWM_Click;
            // 
            // cmbSites
            // 
            cmbSites.FormattingEnabled = true;
            cmbSites.Location = new Point(12, 12);
            cmbSites.Name = "cmbSites";
            cmbSites.Size = new Size(110, 23);
            cmbSites.TabIndex = 25;
            cmbSites.Text = "接続サイトを選んでください";
            cmbSites.SelectedIndexChanged += UpdateScraperByUI;
            // 
            // lblDD0
            // 
            lblDD0.AutoSize = true;
            lblDD0.Location = new Point(438, 20);
            lblDD0.Name = "lblDD0";
            lblDD0.Size = new Size(38, 15);
            lblDD0.TabIndex = 28;
            lblDD0.Text = "label6";
            // 
            // lblDD1
            // 
            lblDD1.AutoSize = true;
            lblDD1.Location = new Point(546, 20);
            lblDD1.Name = "lblDD1";
            lblDD1.Size = new Size(38, 15);
            lblDD1.TabIndex = 29;
            lblDD1.Text = "label6";
            // 
            // lblDD2
            // 
            lblDD2.AutoSize = true;
            lblDD2.Location = new Point(652, 20);
            lblDD2.Name = "lblDD2";
            lblDD2.Size = new Size(38, 15);
            lblDD2.TabIndex = 30;
            lblDD2.Text = "label7";
            // 
            // txtLimit
            // 
            txtLimit.Location = new Point(12, 543);
            txtLimit.Name = "txtLimit";
            txtLimit.Size = new Size(100, 23);
            txtLimit.TabIndex = 31;
            txtLimit.Text = "***";
            // 
            // lblLimit
            // 
            lblLimit.AutoSize = true;
            lblLimit.Location = new Point(12, 525);
            lblLimit.Name = "lblLimit";
            lblLimit.Size = new Size(47, 15);
            lblLimit.TabIndex = 32;
            lblLimit.Text = "リミッター";
            // 
            // txtResult
            // 
            txtResult.Location = new Point(157, 14);
            txtResult.Name = "txtResult";
            txtResult.Size = new Size(247, 23);
            txtResult.TabIndex = 33;
            txtResult.Text = "1.5";
            // 
            // button3
            // 
            button3.Location = new Point(157, 43);
            button3.Name = "button3";
            button3.Size = new Size(110, 25);
            button3.TabIndex = 34;
            button3.Text = "CSV読み込み";
            button3.UseVisualStyleBackColor = true;
            button3.Click += btnLoadCsv_Click;
            // 
            // label_l
            // 
            label_l.AutoSize = true;
            label_l.Location = new Point(821, 22);
            label_l.Name = "label_l";
            label_l.Size = new Size(38, 15);
            label_l.TabIndex = 35;
            label_l.Text = "label7";
            // 
            // label_m
            // 
            label_m.AutoSize = true;
            label_m.Location = new Point(916, 20);
            label_m.Name = "label_m";
            label_m.Size = new Size(38, 15);
            label_m.TabIndex = 36;
            label_m.Text = "label7";
            // 
            // label_h
            // 
            label_h.AutoSize = true;
            label_h.Location = new Point(1002, 20);
            label_h.Name = "label_h";
            label_h.Size = new Size(38, 15);
            label_h.TabIndex = 37;
            label_h.Text = "label7";
            // 
            // label_VP
            // 
            label_VP.AutoSize = true;
            label_VP.Location = new Point(1112, 9);
            label_VP.Name = "label_VP";
            label_VP.Size = new Size(38, 15);
            label_VP.TabIndex = 38;
            label_VP.Text = "label7";
            // 
            // labelL
            // 
            labelL.AutoSize = true;
            labelL.Location = new Point(872, 53);
            labelL.Name = "labelL";
            labelL.Size = new Size(38, 15);
            labelL.TabIndex = 39;
            labelL.Text = "label7";
            // 
            // labelR
            // 
            labelR.AutoSize = true;
            labelR.Location = new Point(965, 53);
            labelR.Name = "labelR";
            labelR.Size = new Size(38, 15);
            labelR.TabIndex = 40;
            labelR.Text = "label7";
            // 
            // txtEdgeLimit
            // 
            txtEdgeLimit.Location = new Point(1207, 13);
            txtEdgeLimit.Name = "txtEdgeLimit";
            txtEdgeLimit.Size = new Size(73, 23);
            txtEdgeLimit.TabIndex = 41;
            txtEdgeLimit.Text = "1.2";
            // 
            // txtRiskLimit
            // 
            txtRiskLimit.Location = new Point(1207, 45);
            txtRiskLimit.Name = "txtRiskLimit";
            txtRiskLimit.Size = new Size(73, 23);
            txtRiskLimit.TabIndex = 42;
            txtRiskLimit.Text = "0.8";
            // 
            // rbDice
            // 
            rbDice.AutoSize = true;
            rbDice.Location = new Point(10, 30);
            rbDice.Name = "rbDice";
            rbDice.Size = new Size(48, 19);
            rbDice.TabIndex = 43;
            rbDice.TabStop = true;
            rbDice.Text = "Dice";
            rbDice.UseVisualStyleBackColor = true;
            rbDice.CheckedChanged += UpdateScraperByUI;
            // 
            // rbUltimate
            // 
            rbUltimate.AutoSize = true;
            rbUltimate.Location = new Point(10, 55);
            rbUltimate.Name = "rbUltimate";
            rbUltimate.Size = new Size(69, 19);
            rbUltimate.TabIndex = 44;
            rbUltimate.TabStop = true;
            rbUltimate.Text = "Ultimate";
            rbUltimate.UseVisualStyleBackColor = true;
            rbUltimate.CheckedChanged += UpdateScraperByUI;
            // 
            // groupBox1
            // 
            groupBox1.Controls.Add(rbDice);
            groupBox1.Controls.Add(rbUltimate);
            groupBox1.Location = new Point(12, 74);
            groupBox1.Name = "groupBox1";
            groupBox1.Size = new Size(110, 89);
            groupBox1.TabIndex = 45;
            groupBox1.TabStop = false;
            groupBox1.Text = "Game";
            // 
            // button1
            // 
            button1.Location = new Point(1433, 17);
            button1.Name = "button1";
            button1.Size = new Size(74, 20);
            button1.TabIndex = 46;
            button1.Text = "button1";
            button1.UseVisualStyleBackColor = true;
            button1.Click += button1_Click;
            // 
            // lblMOM
            // 
            lblMOM.AutoSize = true;
            lblMOM.Location = new Point(1112, 34);
            lblMOM.Name = "lblMOM";
            lblMOM.Size = new Size(38, 15);
            lblMOM.TabIndex = 47;
            lblMOM.Text = "MOM";
            // 
            // lblScore
            // 
            lblScore.AutoSize = true;
            lblScore.Location = new Point(1112, 62);
            lblScore.Name = "lblScore";
            lblScore.Size = new Size(36, 15);
            lblScore.TabIndex = 48;
            lblScore.Text = "Score";
            // 
            // Form1
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1559, 590);
            Controls.Add(lblScore);
            Controls.Add(lblMOM);
            Controls.Add(button1);
            Controls.Add(groupBox1);
            Controls.Add(txtRiskLimit);
            Controls.Add(txtEdgeLimit);
            Controls.Add(labelR);
            Controls.Add(labelL);
            Controls.Add(label_VP);
            Controls.Add(label_h);
            Controls.Add(label_m);
            Controls.Add(label_l);
            Controls.Add(button3);
            Controls.Add(txtResult);
            Controls.Add(lblLimit);
            Controls.Add(txtLimit);
            Controls.Add(lblDD2);
            Controls.Add(lblDD1);
            Controls.Add(lblDD0);
            Controls.Add(cmbSites);
            Controls.Add(btnSetHWM);
            Controls.Add(label5);
            Controls.Add(txtRisk);
            Controls.Add(label4);
            Controls.Add(txtDrawdown);
            Controls.Add(label3);
            Controls.Add(txtHWM);
            Controls.Add(btnLogin);
            Controls.Add(dgvLogs);
            Controls.Add(btnStop);
            Controls.Add(btnStart);
            Controls.Add(label2);
            Controls.Add(label1);
            Controls.Add(txtStopLoss);
            Controls.Add(txtTakeProfit);
            Controls.Add(richTextBox1);
            Name = "Form1";
            Text = "TriedRoll_Core";
            ((System.ComponentModel.ISupportInitialize)dgvLogs).EndInit();
            groupBox1.ResumeLayout(false);
            groupBox1.PerformLayout();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion
        private RichTextBox richTextBox1;
        private TextBox txtTakeProfit;
        private TextBox txtStopLoss;
        private Label label1;
        private Label label2;
        private Button btnStart;
        private Button btnStop;
        private DataGridView dgvLogs;
        private Button btnAnalyze;
        private Button btnLogin;
        private Label label3;
        private TextBox txtHWM;
        private Label label4;
        private TextBox txtDrawdown;
        private Label label5;
        private TextBox txtRisk;
        private Button btnSetHWM;
        private ComboBox cmbSites;
        private Label lblDD0;
        private Label lblDD1;
        private Label lblDD2;
        private TextBox txtLimit;
        private Label lblLimit;
        private TextBox txtResult;
        private Button button3;
        private Label label_l;
        private Label label_m;
        private Label label_h;
        private Label label_VP;
        private Label labelL;
        private Label labelR;
        private TextBox txtEdgeLimit;
        private TextBox txtRiskLimit;
        private RadioButton rbDice;
        private RadioButton rbUltimate;
        private GroupBox groupBox1;
        private Button button1;
        private Label lblMOM;
        private Label label6;
        private Label lblScore;
    }
}
