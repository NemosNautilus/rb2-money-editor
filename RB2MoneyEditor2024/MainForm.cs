using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows.Forms;
using System.IO;
using System.Linq;
using System.Text;
using RB2MoneyEditor2025.x360;
using System.Reflection;

namespace RB2MoneyEditor2025
{
    public partial class MainForm : System.Windows.Forms.Form
    {        
        private string inputFile;

        private List<Character> characters = new List<Character>();
        private byte[] decryptedSave, originalFile, header, ps3Header;
        private uint xorKey;
        private bool loading;
        private int selected = -1;

        public MainForm()
        {
            InitializeComponent();
            SelectPlayer(-1);
        }

        private void roster_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!loading && roster.SelectedIndices.Count > 0)
                SelectPlayer(roster.SelectedIndices[0]);
        }

        private void maxAll_Click(object sender, EventArgs e)
        {
            foreach (var c in characters) c.Amount = int.MaxValue.ToString();
            SelectPlayer(selected);
        }

        private void reset_Click(object sender, EventArgs e)
        {
            if (selected < 0) return;
            characters[selected].Reset();
            SelectPlayer(selected);
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            e.Cancel = !CanDiscard();
        }

        private bool CanDiscard()
        {
            return !characters.Any(c => c.Changed) || MessageBox.Show("Discard unsaved edits?", Text,
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
        }

        private void SelectPlayer(int index)
        {
            loading = true;
            selected = index;
            var c = index < 0 ? null : characters[index];
            txtName.ReadOnly = txtNewMoney.ReadOnly = c == null;
            btnMaxMoney.Enabled = maxAll.Enabled = c != null;
            txtName.Text = c?.Name ?? "";
            txtCurrentMoney.Text = c?.OriginalMoney.ToString("N0") ?? "";
            txtNewMoney.Text = c?.Amount ?? "";
            txtOffset.Text = c?.MoneyOffset.ToString() ?? "";
            loading = false;
            RefreshEdits();
        }

        private void txtNewMoney_TextChanged(object sender, EventArgs e)
        {
            if (loading || selected < 0) return;
            characters[selected].Name = txtName.Text;
            characters[selected].Amount = txtNewMoney.Text;
            RefreshEdits();
        }

        private void RefreshEdits()
        {
            int changes = characters.Count(c => c.Changed);
            btnSave.Enabled = changes > 0 && characters.All(c => c.Valid);
            reset.Enabled = selected >= 0 && characters[selected].Changed;
            status.Text = selected < 0 ? "Open or drop a save file" :
                characters.Count + " characters   /   " + changes + " edited";
            hint.Text = selected < 0 ? "" : "Name must use " + characters[selected].NameSize + " UTF-8 bytes.";
            for (int i = 0; i < characters.Count; i++)
            {
                var c = characters[i];
                var row = roster.Items[i];
                row.Text = (!c.Valid ? "! " : c.Changed ? "* " : "") + c.Name;
                int value;
                row.SubItems[1].Text = int.TryParse(c.Amount, out value) ? value.ToString("N0") : "Invalid";
                row.ForeColor = c.Valid ? System.Drawing.Color.Black : System.Drawing.Color.Firebrick;
            }
            if (selected >= 0 && !characters[selected].Valid)
                hint.Text = "Use " + characters[selected].NameSize + " UTF-8 bytes for the name.\r\nMoney must be 0 to 2,147,483,647.";
            else if (characters.Any(c => !c.Valid)) hint.Text += "\r\nCheck rows marked ! before saving.";
        }

        private void btnOpen_Click(object obj0, EventArgs obj1)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog();
            openFileDialog.Title = "Select your 'band' save game file";
            if (openFileDialog.ShowDialog() == DialogResult.OK)
            {
                ValidateInputFile(openFileDialog.FileName);
            }
        }

        public static uint dtb_xor(uint data)
        {
            uint val = ((data - ((data / 0x1F31D) * 0x1F31D)) * 0x41A7) - ((data / 0x1F31D) * 0xB14);
            if ((int)val <= 0)
            {
                val = (val - 0x80000000) - 1;
            }
            return val;
        }

        public byte[] dtb_decrypt(byte[] input)
        {
            xorKey = BitConverter.ToUInt32(input, 0);
            int outSize = input.Length - 4;
            byte[] output = new byte[outSize];

            for (int i = 0; i < outSize; i++)
            {
                xorKey = dtb_xor(xorKey);
                output[i] = (byte)(input[i + 4] ^ (xorKey & 0xff));
            }

            return output;
        }

        public byte[] dtb_encrypt(byte[] input)
        {
            xorKey = BitConverter.ToUInt32(header, 4);
            
            int outSize = checked(input.Length + 4);
            byte[] output = new byte[outSize];

            Array.Copy(BitConverter.GetBytes(xorKey), output, 4);
            for (int i = 4; i < outSize; i++)
            {
                xorKey = dtb_xor(xorKey);
                output[i] = (byte)(input[i - 4] ^ (xorKey & 0xff));
            }

            return output;
        }


        private static byte[] Extract(string path)
        {
            var package = new STFSPackage(path);
            try
            {
                if (!package.ParseSuccess) throw new InvalidDataException("Invalid Xbox package.");
                var entry = package.GetFile("save.dat");
                if (entry == null) throw new InvalidDataException("Missing save.dat.");
                return entry.Extract();
            }
            finally { package.CloseIO(); }
        }

        private void ValidateInputFile(string path)
        {
            if (!CanDiscard()) return;
            try { LoadSave(path, 0); }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Cannot open save"); }
        }

        internal void LoadSave(string path, int index)
        {
            bool ps3 = string.Equals(Path.GetFileName(path), "RB2.SAV", StringComparison.OrdinalIgnoreCase);
            if (!ps3 && VariousFunctions.ReadFileType(path) != XboxFileType.STFS)
                throw new InvalidDataException("Choose an Xbox 360 band file or PS3 RB2.SAV.");
            var original = File.ReadAllBytes(path);
            var payload = ps3 ? original : Extract(path);
            int prefix = ps3 ? 145 : 0;
            if (payload == null || payload.Length < 24 + prefix) throw new InvalidDataException("Incomplete save.");
            var plain = dtb_decrypt(payload.Skip(4).ToArray());
            var data = plain.Skip(prefix).ToArray();
            string band;
            var parsed = Character.Parse(data, out band);
            inputFile = path;
            originalFile = original;
            header = payload.Take(8).ToArray();
            ps3Header = plain.Take(prefix).ToArray();
            decryptedSave = data;
            characters = parsed;
            txtBand.Text = band;
            loading = true;
            roster.Items.Clear();
            foreach (var c in characters) roster.Items.Add(new ListViewItem(new[] { c.Name, "" }));
            roster.Items[index].Selected = true;
            roster.Items[index].EnsureVisible();
            SelectPlayer(index);
        }

        private static void Inject(string path, byte[] payload)
        {
            var kv = new RSAParams(Path.Combine(Application.StartupPath, "KV.bin"));
            if (!kv.Valid) throw new InvalidDataException("Check KV.bin in the editor folder.");
            var package = new STFSPackage(path);
            try
            {
                if (!package.ParseSuccess || !package.GetFile("save.dat").Inject(new DJsIO(payload, true))
                    || !package.FlushPackage(kv) || !package.UpdateHeader(kv))
                    throw new IOException("Could not update or sign the Xbox package.");
            }
            finally { package.CloseIO(); }
        }

        internal void WriteFile()
        {
            var data = (byte[])decryptedSave.Clone();
            foreach (var c in characters.Where(c => c.Changed)) c.Apply(data);
            string ignored;
            var edited = Character.Parse(data, out ignored);
            for (int i = 0; i < characters.Count; i++)
            {
                if (edited[i].OriginalName != characters[i].Name ||
                    edited[i].OriginalMoney != int.Parse(characters[i].Amount, CultureInfo.InvariantCulture) ||
                    edited[i].MoneyOffset != characters[i].MoneyOffset)
                    throw new InvalidDataException("Edited character failed verification.");
            }
            byte[] plain = ps3Header.Concat(data).ToArray();
            var payload = header.Take(4).Concat(dtb_encrypt(plain)).ToArray();
            string temp = inputFile + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                bool ps3 = ps3Header.Length != 0;
                File.WriteAllBytes(temp, ps3 ? payload : originalFile);
                if (!ps3) Inject(temp, payload);
                var check = ps3 ? File.ReadAllBytes(temp) : Extract(temp);
                if (!check.SequenceEqual(payload) || !dtb_decrypt(check.Skip(4).ToArray()).SequenceEqual(plain))
                    throw new IOException("Saved data failed verification.");
                if (!File.ReadAllBytes(inputFile).SequenceEqual(originalFile))
                    throw new IOException("File changed outside the editor. Reopen it before saving.");
                string backup = inputFile + ".bak";
                if (!File.Exists(backup)) File.Copy(inputFile, backup);
                File.Replace(temp, inputFile, null);
                LoadSave(inputFile, selected);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            try { WriteFile(); MessageBox.Show("Changes saved and verified.", Text); }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Save error", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void btnAbout_Click(object sender, EventArgs e)
        {
            MessageBox.Show("Rock Band 2 Money Editor (2025) " + GetAppVersion() + "\n\nInspired by an executable dating back to 2012 by an unknown creator\n" +
                "Original executable refuses to run and it is unknown if it actually worked - based on thorough decompilation of the obfuscated" +
                " source code it is my opinion that it would not actually work\n\nThis version was originally created by Nemo in 2025 as a proof of concept " +
                "based on the decompiled source code of the original, plus the necessary DTB decryption routines taken from StackOverflow0x's Rock Band 3 Save " +
                "Game Scores Editor and further improvements by Nemo\n\nEnjoy", "About", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private static string GetAppVersion()
        {
            var vers = Assembly.GetExecutingAssembly().GetName().Version;
            return "v" + String.Format("{0}.{1}.{2}", vers.Major, vers.Minor, vers.Build);

        }
        private void btnMaxMoney_Click(object sender, EventArgs e)
        {
            txtNewMoney.Text = int.MaxValue.ToString();            
        }

        private void MainForm_DragEnter(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
                e.Effect = DragDropEffects.All;
        }

        private void MainForm_DragDrop(object sender, DragEventArgs e)
        {
            var files = (string[])e.Data.GetData(DataFormats.FileDrop);
            ValidateInputFile(files[0]);
        }
    }
}
