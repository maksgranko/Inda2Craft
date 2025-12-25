namespace IndaLauncherUpdater
{
    partial class IndaUpdater
    {
        /// <summary>
        /// Обязательная переменная конструктора.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Освободить все используемые ресурсы.
        /// </summary>
        /// <param name="disposing">истинно, если управляемый ресурс должен быть удален; иначе ложно.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Код, автоматически созданный конструктором форм Windows

        /// <summary>
        /// Требуемый метод для поддержки конструктора — не изменяйте 
        /// содержимое этого метода с помощью редактора кода.
        /// </summary>
        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(IndaUpdater));
            this.progressBar = new System.Windows.Forms.ProgressBar();
            this.Description = new System.Windows.Forms.Label();
            this.DownloadValue = new System.Windows.Forms.Label();
            this.Cancel = new System.Windows.Forms.Button();
            this.SuspendLayout();
            // 
            // progressBar
            // 
            this.progressBar.Location = new System.Drawing.Point(12, 38);
            this.progressBar.Name = "progressBar";
            this.progressBar.Size = new System.Drawing.Size(349, 17);
            this.progressBar.TabIndex = 0;
            // 
            // Description
            // 
            this.Description.Font = new System.Drawing.Font("Microsoft Sans Serif", 10F);
            this.Description.Location = new System.Drawing.Point(9, 8);
            this.Description.Name = "Description";
            this.Description.Size = new System.Drawing.Size(352, 27);
            this.Description.TabIndex = 1;
            this.Description.Text = "Получение информации о обновлениях...";
            this.Description.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.Description.UseCompatibleTextRendering = true;
            // 
            // DownloadValue
            // 
            this.DownloadValue.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.DownloadValue.Font = new System.Drawing.Font("Microsoft Sans Serif", 10F);
            this.DownloadValue.Location = new System.Drawing.Point(9, 64);
            this.DownloadValue.Name = "DownloadValue";
            this.DownloadValue.Size = new System.Drawing.Size(264, 23);
            this.DownloadValue.TabIndex = 2;
            this.DownloadValue.UseCompatibleTextRendering = true;
            // 
            // Cancel
            // 
            this.Cancel.Location = new System.Drawing.Point(279, 64);
            this.Cancel.Name = "Cancel";
            this.Cancel.Size = new System.Drawing.Size(82, 23);
            this.Cancel.TabIndex = 3;
            this.Cancel.Text = "Отмена";
            this.Cancel.UseVisualStyleBackColor = true;
            this.Cancel.Click += new System.EventHandler(this.Cancel_Click);
            // 
            // IndaUpdater
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(373, 94);
            this.Controls.Add(this.Cancel);
            this.Controls.Add(this.DownloadValue);
            this.Controls.Add(this.Description);
            this.Controls.Add(this.progressBar);
            this.DoubleBuffered = true;
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "IndaUpdater";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Inda Updater";
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.ProgressBar progressBar;
        private System.Windows.Forms.Label Description;
        private System.Windows.Forms.Label DownloadValue;
        private System.Windows.Forms.Button Cancel;
    }
}

