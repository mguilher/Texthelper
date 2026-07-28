using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Xml.Linq;
using TextHelper.Properties;

namespace TextHelper
{
    public partial class FrmText : Form
    {

        private List<string> _tokens;
        public FrmText()
        {
            InitializeComponent();
            _tokens = new List<string>();
        }

        public List<string> GetList()
        {
            if (string.IsNullOrWhiteSpace(txtInput.Text))
            {
                MessageBox.Show(Resources.NoInputValue, Resources.Alert);
                return null;
            }

            if (string.IsNullOrWhiteSpace(txtSeparator.Text))
            {
                MessageBox.Show(Resources.NoSeparatorValue, Resources.Alert);
                return null;
            }
            string separator = (txtSeparator.Text == "\\n" ? Environment.NewLine : txtSeparator.Text);
            return txtInput.Text.Split(separator.ToCharArray(), StringSplitOptions.RemoveEmptyEntries).ToList();
        }

        public List<string> GetListOutput()
        {
            if (string.IsNullOrWhiteSpace(txtOutput.Text))
            {
                MessageBox.Show(Resources.NoOutputValue, Resources.Alert);
                return null;
            }

            if (string.IsNullOrWhiteSpace(txtSeparator.Text))
            {
                MessageBox.Show(Resources.NoSeparatorValue, Resources.Alert);
                return null;
            }
            string separator = (txtSeparator.Text == "\\n" ? Environment.NewLine : txtSeparator.Text);
            return txtOutput.Text.Split(separator.ToCharArray(), StringSplitOptions.RemoveEmptyEntries).ToList();
        }

        public string ReplaceList(List<string> list)
        {
            if (list == null || list.Count == 0)
            {
                MessageBox.Show(Resources.NoInputValue, Resources.Alert);
                return null;
            }

            if (string.IsNullOrWhiteSpace(txtTemplate.Text))
            {
                MessageBox.Show(Resources.NoTemplateData, Resources.Alert);
                return null;
            }

            if (_tokens.Count == 0)
            {
                MessageBox.Show(Resources.NoReplaceToken, Resources.Alert);
                return null;
            }

            string template = txtTemplate.Text;
            string toke = _tokens[0];
            var sb = new StringBuilder();
            foreach (string s in list)
            {
                sb.AppendLine(template.Replace(toke, s));
            }

            return sb.ToString();
        }

        public List<List<string>> GetMultList()
        {
            if (string.IsNullOrWhiteSpace(txtInput.Text))
            {
                MessageBox.Show(Resources.NoInputValue, Resources.Alert);
                return null;
            }

            if (string.IsNullOrWhiteSpace(txtSeparator.Text))
            {
                MessageBox.Show(Resources.NoSeparatorValue, Resources.Alert);
                return null;
            }

            if (string.IsNullOrWhiteSpace(txtInnerSeparator.Text))
            {
                MessageBox.Show(Resources.NoSeparatorValue, Resources.Alert);
                return null;
            }

            string separator = (txtSeparator.Text == "\\n" ? Environment.NewLine : txtSeparator.Text);
            string innerSeparator = (txtInnerSeparator.Text == "\\n" ? Environment.NewLine : txtInnerSeparator.Text);


            separator = (txtSeparator.Text == "\\s" ? " " : txtSeparator.Text);
            innerSeparator = (txtInnerSeparator.Text == "\\s" ? " " : txtInnerSeparator.Text);

            var list = new List<List<string>>();

            foreach (string s in txtInput.Text.Split(separator.ToCharArray(), StringSplitOptions.RemoveEmptyEntries))
            {
                list.Add(s.Split(innerSeparator.ToCharArray(), StringSplitOptions.RemoveEmptyEntries).ToList());
            }

            return list;
        }

        public string SplitReplaceList(List<List<string>> list)
        {
            if (list == null || list.Count == 0)
            {
                MessageBox.Show(Resources.NoInputValue, Resources.Alert);
                return null;
            }

            if (string.IsNullOrWhiteSpace(txtTemplate.Text))
            {
                MessageBox.Show(Resources.NoTemplateData, Resources.Alert);
                return null;
            }

            if (_tokens.Count == 0)
            {
                MessageBox.Show(Resources.NoReplaceToken, Resources.Alert);
                return null;
            }

            if (list[0].Count != _tokens.Count)
            {
                MessageBox.Show(Resources.NumberDifferentReplaceToken, Resources.Alert);
                return null;
            }


            string template = txtTemplate.Text;

            var sb = new StringBuilder();
            foreach (List<string> l in list)
            {
                int i = 0;
                string temp = template;
                foreach (string s in l)
                {
                    if (_tokens.Count > i)
                    {
                        temp = temp.Replace(_tokens[i], s);
                    }
                    i++;
                }
                sb.AppendLine(temp);
            }

            return sb.ToString();
        }

        public string ConcatenateList(List<string> list)
        {
            if (list == null || list.Count == 0)
            {
                MessageBox.Show(Resources.NoInputValue, Resources.Alert);
                return null;
            }

            if (string.IsNullOrWhiteSpace(txtStart.Text))
            {
                MessageBox.Show(Resources.NoStartValue, Resources.Alert);
                return null;
            }

            if (string.IsNullOrWhiteSpace(txtEnd.Text))
            {
                MessageBox.Show(Resources.NoEndValue, Resources.Alert);
                return null;
            }
            string start = txtStart.Text;
            string end = txtEnd.Text;
            var sb = new StringBuilder();
            foreach (string s in list)
            {
                sb.AppendLine(string.Format("{0}{1}{2}", start, s, end));
            }

            return sb.ToString();
        }

        public string ConcatenateReplaceList(List<string> list)
        {
            if (list == null || list.Count == 0)
            {
                MessageBox.Show(Resources.NoInputValue, Resources.Alert);
                return null;
            }

            if (string.IsNullOrWhiteSpace(txtStart.Text))
            {
                MessageBox.Show(Resources.NoStartValue, Resources.Alert);
                return null;
            }

            if (string.IsNullOrWhiteSpace(txtEnd.Text))
            {
                MessageBox.Show(Resources.NoEndValue, Resources.Alert);
                return null;
            }
            if (string.IsNullOrWhiteSpace(txtTemplate.Text))
            {
                MessageBox.Show(Resources.NoTemplateData, Resources.Alert);
                return null;
            }

            if (string.IsNullOrWhiteSpace(txtReplaceToken.Text) && _tokens.Count == 0)
            {
                MessageBox.Show(Resources.NoReplaceToken, Resources.Alert);
                return null;
            }
            string template = txtTemplate.Text;
            string toke = txtReplaceToken.Text;

            if (string.IsNullOrWhiteSpace(toke) && _tokens.Count > 0)
            {
                toke = _tokens[0];
            }
            string start = txtStart.Text;
            string end = txtEnd.Text;
            var sb = new StringBuilder();
            foreach (string s in list)
            {
                sb.AppendLine(string.Format("{0}{1}{2}", start, template.Replace(toke, s), end));
            }

            return sb.ToString();
        }

        public string SortList(List<string> list, bool isAz)
        {
            if (list == null || list.Count == 0)
            {
                MessageBox.Show(Resources.NoInputValue, Resources.Alert);
                return null;
            }

            var sb = new StringBuilder();
            list.Sort();

            if (!isAz)
            {
                list.Reverse();
            }

            foreach (string s in list)
            {
                sb.AppendLine(s);
            }

            return sb.ToString();
        }

        private void BtnReplaceListClick(object sender, EventArgs e)
        {
            try
            {
                var list = GetList();
                if (list != null)
                {
                    string result = ReplaceList(list);
                    txtOutput.Text = result;
                }
            }
            catch (Exception ex)
            {
                txtOutput.Text = ex.ToString();
            }
        }

        private void BtnConcatenateListClick(object sender, EventArgs e)
        {
            try
            {
                var list = GetList();
                if (list != null)
                {
                    string result = ConcatenateList(list);
                    txtOutput.Text = result;
                }
            }
            catch (Exception ex)
            {
                txtOutput.Text = ex.ToString();
            }
        }

        private void BtnConcatenateReplaceListClick(object sender, EventArgs e)
        {
            try
            {
                var list = GetList();
                if (list != null)
                {
                    string result = ConcatenateReplaceList(list);
                    txtOutput.Text = result;
                }
            }
            catch (Exception ex)
            {
                txtOutput.Text = ex.ToString();
            }
        }

        private void BtnSortByAzClick(object sender, EventArgs e)
        {
            try
            {
                var list = GetListOutput();
                if (list != null)
                {
                    string result = SortList(list, true);
                    txtOutput.Text = result;
                }
            }
            catch (Exception ex)
            {
                txtOutput.Text = ex.ToString();
            }
        }

        private void BtnSortByZaClick(object sender, EventArgs e)
        {
            try
            {
                var list = GetListOutput();
                if (list != null)
                {
                    string result = SortList(list, false);
                    txtOutput.Text = result;
                }
            }
            catch (Exception ex)
            {
                txtOutput.Text = ex.ToString();
            }
        }

        private void BtnSetOutToIn_Click(object sender, EventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(txtOutput.Text))
                {
                    MessageBox.Show(Resources.NoOutputValue, Resources.Alert);
                }
                else
                {
                    txtInput.Text = txtOutput.Text;
                }
            }
            catch (Exception ex)
            {
                txtOutput.Text = ex.ToString();
            }
        }

        private void BtnSetOutToClipboard_Click(object sender, EventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(txtOutput.Text))
                {
                    MessageBox.Show(Resources.NoOutputValue, Resources.Alert);
                }
                else
                {
                    Clipboard.SetText(txtOutput.Text, TextDataFormat.Text);
                }
            }
            catch (Exception ex)
            {
                txtOutput.Text = ex.ToString();
            }
        }

        private void BtnSplitReplaceList_Click(object sender, EventArgs e)
        {
            try
            {
                var list = GetMultList();
                if (list != null)
                {
                    string result = SplitReplaceList(list);
                    txtOutput.Text = result;
                }
            }
            catch (Exception ex)
            {
                txtOutput.Text = ex.ToString();
            }
        }

        private void BtnPropertiesToInstace_Click(object sender, EventArgs e)
        {

            if (string.IsNullOrWhiteSpace(txtVariableName.Text))
            {
                MessageBox.Show(Resources.NoVariableNameData, Resources.Alert);
                return;
            }

            if (string.IsNullOrWhiteSpace(txtTypeName.Text))
            {
                MessageBox.Show(Resources.NoTypeNameData, Resources.Alert);
                return;
            }

            try
            {
                List<string> list = GetList();
                var helper = new PropertyParser();
                if (list != null)
                {
                    string result = helper.ToInstace(helper.Parser(list), txtVariableName.Text, txtTypeName.Text);
                    txtOutput.Text = result;
                }
            }
            catch (Exception ex)
            {
                txtOutput.Text = ex.ToString();
            }
        }

        private void btnPropertiesToAssignment_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtVariableName.Text))
            {
                MessageBox.Show(Resources.NoVariableNameData, Resources.Alert);
                return;
            }

            try
            {
                List<string> list = GetList();
                var helper = new PropertyParser();
                if (list != null)
                {
                    string result = helper.ToAssignment(helper.Parser(list), txtVariableName.Text);
                    txtOutput.Text = result;
                }
            }
            catch (Exception ex)
            {
                txtOutput.Text = ex.ToString();
            }
        }

        private void btnAddToken_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtReplaceToken.Text))
            {
                MessageBox.Show(Resources.NoReplaceToken, Resources.Alert);
                return;
            }

            try
            {
                if (_tokens.Count > 0)
                {
                    var item = _tokens.FirstOrDefault(a => a.Equals(txtReplaceToken.Text));
                    if (string.IsNullOrWhiteSpace(item))
                    {
                        _tokens.Add(txtReplaceToken.Text);
                        txtReplaceToken.Clear();
                    }
                    else
                    {
                        MessageBox.Show(Resources.ReplaceTokenAlready, Resources.Alert);
                    }

                }
                else
                {
                    _tokens.Add(txtReplaceToken.Text);
                    txtReplaceToken.Clear();
                }

                lbTokens.Items.Clear();
                lbTokens.Items.AddRange(_tokens.ToArray());
            }
            catch (Exception ex)
            {
                txtOutput.Text = ex.ToString();
            }
        }

        private void btnSortInputByAz_Click(object sender, EventArgs e)
        {
            try
            {
                var list = GetList();
                if (list != null)
                {
                    string result = SortList(list, false);
                    txtInput.Text = result;
                }
            }
            catch (Exception ex)
            {
                txtOutput.Text = ex.ToString();
            }
        }

        private void btnSortInputByZa_Click(object sender, EventArgs e)
        {
            try
            {
                var list = GetList();
                if (list != null)
                {
                    string result = SortList(list, true);
                    txtInput.Text = result;
                }
            }
            catch (Exception ex)
            {
                txtOutput.Text = ex.ToString();
            }
        }

        private void btnReplicate_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtQuantityReplicate.Text))
            {
                MessageBox.Show(Resources.NoQuantityToReplicate, Resources.Alert);
                return;
            }


            if (!int.TryParse(txtQuantityReplicate.Text, out int quantity))
            {
                MessageBox.Show(Resources.QuantityToReplicateInt, Resources.Alert);
                return;
            }

            try
            {
                var sb = new StringBuilder();
                char character = 'A';
                for (int i = 0; i < quantity; i++)
                {
                    sb.AppendLine(txtInput.Text.Replace("[N]", i.ToString()).Replace("[C]", (character++).ToString()));
                }
                txtOutput.Text = sb.ToString();
            }
            catch (Exception ex)
            {
                txtOutput.Text = ex.ToString();
            }
        }

        private void btnDeleteToken_Click(object sender, EventArgs e)
        {
            if (_tokens.Count == 0)
            {
                MessageBox.Show(Resources.NoReplaceToken, Resources.Alert);
                return;
            }

            if (lbTokens.SelectedItems.Count == 0)
            {
                MessageBox.Show(Resources.NoReplaceToken, Resources.Alert);
                return;
            }

            try
            {
                foreach (string item in lbTokens.SelectedItems)
                {
                    _tokens.Remove(item);
                }

                lbTokens.Items.Clear();
                lbTokens.Items.AddRange(_tokens.ToArray());
            }
            catch (Exception ex)
            {
                txtOutput.Text = ex.ToString();
            }
        }

        private void btnClearTokens_Click(object sender, EventArgs e)
        {
            try
            {
                lbTokens.Items.Clear();
                _tokens.Clear();
            }
            catch (Exception ex)
            {
                txtOutput.Text = ex.ToString();
            }
        }

        private void btnLoadTokens_Click(object sender, EventArgs e)
        {
            try
            {
                string innerSeparator = txtInnerSeparator.Text;
                if (string.IsNullOrWhiteSpace(innerSeparator))
                {
                    MessageBox.Show(Resources.NoSeparatorValue, Resources.Alert);
                    return;
                }
                var frm = new FrmLoadTokenDialog(innerSeparator);
                var result = frm.ShowDialog();
                if (result == DialogResult.OK)
                {
                    var tokens = frm.Result;
                    _tokens = tokens.Split(innerSeparator.ToCharArray(), StringSplitOptions.RemoveEmptyEntries).ToList();
                    lbTokens.Items.Clear();
                    lbTokens.Items.AddRange(_tokens.Distinct().ToArray());
                }
            }
            catch (Exception ex)
            {
                txtOutput.Text = ex.ToString();
            }
        }

        private void btnLoadCsv_Click(object sender, EventArgs e)
        {
            try
            {
                if (string.IsNullOrEmpty(txtPathCsv.Text))
                {
                    OpenFileDialog dlg = new OpenFileDialog();
                    dlg.Filter = "txt files (*.txt)|*.txt|CSV files (*.csv)|*.csv";
                    dlg.FilterIndex = 2;

                    if (dlg.ShowDialog() == DialogResult.OK)
                    {
                        txtPathCsv.Text = dlg.FileName;
                    }
                }

                if (!string.IsNullOrEmpty(txtPathCsv.Text))
                {
                    txtInput.Text = File.ReadAllText(txtPathCsv.Text);
                }
            }
            catch (Exception ex)
            {
                txtOutput.Text = ex.ToString();
            }
        }

        private void btnLoadListJson_Click(object sender, EventArgs e)
        {
            try
            {

                if (string.IsNullOrEmpty(txtPathJson.Text))
                {
                    OpenFileDialog dlg = new OpenFileDialog();
                    dlg.Filter = "txt files (*.txt)|*.txt|Json files (*.json)|*.json";
                    dlg.FilterIndex = 2;
                    if (dlg.ShowDialog() == DialogResult.OK)
                    {
                        txtPathJson.Text = dlg.FileName;
                    }
                }

                if (!string.IsNullOrEmpty(txtPathJson.Text))
                {
                    string data = File.ReadAllText(txtPathJson.Text);
                    string query = txtJsonSelect.Text;
                    var parser = new JsonTextParser();
                    txtInput.Text = parser.ParserJson(data, query);
                }
            }
            catch (Exception ex)
            {
                txtOutput.Text = ex.ToString();
            }
        }

        private void btnLoadListXml_Click(object sender, EventArgs e)
        {
            try
            {
                if (string.IsNullOrEmpty(txtPathXml.Text))
                {
                    OpenFileDialog dlg = new OpenFileDialog();
                    dlg.Filter = "txt files (*.txt)|*.txt|Json files (*.xml)|*.xml";
                    dlg.FilterIndex = 2;

                    if (dlg.ShowDialog() == DialogResult.OK)
                    {
                        txtPathXml.Text = dlg.FileName;
                    }
                }

                if (!string.IsNullOrEmpty(txtPathXml.Text))
                {
                    string data = File.ReadAllText(txtPathXml.Text);
                    string query = txtXmlSelect.Text;
                    txtInput.Text = ParserXml(data, query);
                }
            }
            catch (Exception ex)
            {
                txtOutput.Text = ex.ToString();
            }
        }

        private string ParserXml(string data, string query)
        {
            throw new NotImplementedException();
        }

        private void btnParserJson_Click(object sender, EventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(txtInput.Text))
                {
                    MessageBox.Show(Resources.NoInputValue, Resources.Alert);
                    return;
                }
                string query = txtJsonSelect.Text;
                var parser = new JsonTextParser();
                txtOutput.Text = parser.ParserJson(txtInput.Text, query);
            }
            catch (Exception ex)
            {
                txtOutput.Text = ex.ToString();
            }
        }

        private void llInfo_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            try
            {
                System.Diagnostics.Process.Start(((LinkLabel)sender).Text);
            }
            catch (Exception ex)
            {
                txtOutput.Text = ex.ToString();
            }
        }

        private void btnCheckSqlInsert_Click(object sender, EventArgs e)
        {
            try
            {
                string txt = txtInput.Text;

                if (!string.IsNullOrEmpty(txt) && txt.IndexOf("(") >= 0 && txt.IndexOf(")") >= 0)
                {
                    int inedexFieldsStart = txt.IndexOf("(") + 1;
                    int inedexFieldsEnd = txt.IndexOf(")");
                    string fields = txt.Substring(inedexFieldsStart, inedexFieldsEnd - inedexFieldsStart);
                    txt = txt.Substring(inedexFieldsEnd + 1);
                    int inedexValuesStart = txt.IndexOf("(") + 1;
                    int inedexValuesEnd = txt.IndexOf(")");
                    string values = txt.Substring(inedexValuesStart, inedexValuesEnd - inedexValuesStart);

                    var fieldsList = fields.Split(",".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);
                    var valuesList = values.Split(",".ToCharArray(), StringSplitOptions.RemoveEmptyEntries);

                    var sb = new StringBuilder();
                    for (int i = 0; i < fieldsList.Length; i++)
                    {
                        sb.AppendLine($"{fieldsList[i]}={valuesList[i]}");
                    }

                    txtOutput.Text = sb.ToString();
                }
            }
            catch (Exception ex)
            {
                txtOutput.Text = ex.ToString();
            }

        }

        private void btnPropertiesToList_Click(object sender, EventArgs e)
        {

            try
            {
                List<string> list = GetList();
                var helper = new PropertyParser();
                if (list != null)
                {
                    var properties = helper.Parser(list);

                    var sb = new StringBuilder();
                    foreach (PropertyModel property in properties)
                    {
                        sb.AppendLine(property.Name);
                    }

                    txtOutput.Text = sb.ToString();
                }
            }
            catch (Exception ex)
            {
                txtOutput.Text = ex.ToString();
            }
        }

        private void btnPropertiesToListWithText_Click(object sender, EventArgs e)
        {
            try
            {
                List<string> list = GetList();
                var helper = new PropertyParser();
                if (list != null)
                {
                    var properties = helper.Parser(list);

                    var sb = new StringBuilder();
                    foreach (PropertyModel property in properties)
                    {
                        sb.AppendLine($"{property.Name};{property.Description}");
                    }

                    txtOutput.Text = sb.ToString();
                }
            }
            catch (Exception ex)
            {
                txtOutput.Text = ex.ToString();
            }
        }

        private void btnJsonToClass_Click(object sender, EventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(txtInput.Text))
                {
                    MessageBox.Show(Resources.NoInputValue, Resources.Alert);
                    return;
                }

                var helper = new PropertyParser();
                txtOutput.Text = helper.JsonToClass(txtInput.Text, chkCustomIsNewtonsoft.Checked);

            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.ToString(), "Erro");
            }
        }

        private void btnTableSqlToClass_Click(object sender, EventArgs e)
        {
            try
            {
                List<string> list = GetList();
                var helper = new TableSqlParser();
                if (list != null)
                {
                    var properties = helper.Parser(list);

                    txtOutput.Text = helper.ToClass(properties);
                }
            }
            catch (Exception ex)
            {
                txtOutput.Text = ex.ToString();
            }
        }

        private void btnClassToMap_Click(object sender, EventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(txtClassName.Text))
                {
                    MessageBox.Show(Resources.NoClassNameValue, Resources.Alert);
                    return;
                }

                List<string> list = GetList();
                var helper = new PropertyParser();
                if (list != null)
                {
                    var properties = helper.Parser(list);

                    txtOutput.Text = helper.ToMapClass(properties, txtClassName.Text);
                }
            }
            catch (Exception ex)
            {
                txtOutput.Text = ex.ToString();
            }
        }

        private void btnTableToClassWithJP_Click(object sender, EventArgs e)
        {
            try
            {
                List<string> list = GetList();
                var helper = new TableSqlParser();
                if (list != null)
                {
                    var properties = helper.Parser(list);

                    txtOutput.Text = helper.ToClass(properties, true);
                }
            }
            catch (Exception ex)
            {
                txtOutput.Text = ex.ToString();
            }
        }

        private void btnPropertiesToAttribution_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtVariableName.Text))
            {
                MessageBox.Show(Resources.NoVariableNameData, Resources.Alert);
                return;
            }

            try
            {
                List<string> list = GetList();
                var helper = new PropertyParser();
                if (list != null)
                {
                    string result = helper.ToAttribution(helper.Parser(list), ";");
                    txtOutput.Text = result;
                }
            }
            catch (Exception ex)
            {
                txtOutput.Text = ex.ToString();
            }
        }

        private void btnPropertiesToAttributionComma_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtVariableName.Text))
            {
                MessageBox.Show(Resources.NoVariableNameData, Resources.Alert);
                return;
            }

            try
            {
                List<string> list = GetList();
                var helper = new PropertyParser();
                if (list != null)
                {
                    string result = helper.ToAttribution(helper.Parser(list), ",");
                    txtOutput.Text = result;
                }
            }
            catch (Exception ex)
            {
                txtOutput.Text = ex.ToString();
            }
        }

        private void btnParameters_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtVariableName.Text))
            {
                MessageBox.Show(Resources.NoVariableNameData, Resources.Alert);
                return;
            }

            try
            {
                List<string> list = GetList();
                var helper = new PropertyParser();
                if (list != null)
                {
                    string result = helper.ToParameters(helper.Parser(list));
                    txtOutput.Text = result;
                }
            }
            catch (Exception ex)
            {
                txtOutput.Text = ex.ToString();
            }
        }

        private void btnPropertiesToState_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtVariableName.Text))
            {
                MessageBox.Show(Resources.NoVariableNameData, Resources.Alert);
                return;
            }

            try
            {
                List<string> list = GetList();
                var helper = new PropertyParser();
                if (list != null)
                {
                    string result = helper.ToState(helper.Parser(list));
                    txtOutput.Text = result;
                }
            }
            catch (Exception ex)
            {
                txtOutput.Text = ex.ToString();
            }
        }

        private void btnPropertiesToTemplate_Click(object sender, EventArgs e)
        {
            try
            {
                List<string> list = GetList();
                var helper = new PropertyParser();
                if (list != null)
                {
                    List<List<string>> lita = helper.Parser(list).Select(a => new List<string>() { a.Name, a.DataType }).ToList();
                    string result = SplitReplaceList(lita);
                    txtOutput.Text = result;
                }
            }
            catch (Exception ex)
            {
                txtOutput.Text = ex.ToString();
            }
        }

        private void btnPropertiesToTypescript_Click(object sender, EventArgs e)
        {
            try
            {
                List<string> list = GetList();
                var helper = new PropertyParser();
                if (list != null)
                {
                    string result = helper.ToTypescript(helper.Parser(list));
                    txtOutput.Text = result;
                }
            }
            catch (Exception ex)
            {
                txtOutput.Text = ex.ToString();
            }
        }

        private void btnTrimList_Click(object sender, EventArgs e)
        {
            try
            {
                var list = GetList();
                if (list != null)
                {
                    string result = TrimList(list, true);
                    txtInput.Text = result;
                }
            }
            catch (Exception ex)
            {
                txtOutput.Text = ex.ToString();
            }
        }

        public string TrimList(List<string> list, bool fuzzy)
        {
            if (list == null || list.Count == 0)
            {
                MessageBox.Show(Resources.NoInputValue, Resources.Alert);
                return null;
            }

            var sb = new StringBuilder();

            foreach (string s in list)
            {
                if (fuzzy)
                {
                    sb.AppendLine(s.TrimStart().TrimEnd().Trim());
                }
                else
                {
                    sb.AppendLine(s.Trim());
                }
            }

            return sb.ToString();
        }

        private void btnFileList_Click(object sender, EventArgs e)
        {
            var folderBrowserDialog1 = new FolderBrowserDialog
            {
                Description = "Select the directory for list files",
                ShowNewFolderButton = false,
                RootFolder = Environment.SpecialFolder.Personal
            };

            var result = folderBrowserDialog1.ShowDialog();
            if (result == DialogResult.OK)
            {
                var list = new List<string>();
                list.AddRange(Directory.GetFiles(folderBrowserDialog1.SelectedPath));
                var sb = new StringBuilder();
                foreach (string s in list)
                {
                    if (chkOnlyFilesName.Checked)
                    {
                        int start = s.LastIndexOf("\\");
                        int end = s.LastIndexOf(".");
                        sb.AppendLine(s.Substring(start + 1, end - start - 1));
                    }
                    else if (chkListFilesPath.Checked)
                    {
                        sb.AppendLine(s);
                    }
                    else
                    {
                        sb.AppendLine(s.Replace($"{folderBrowserDialog1.SelectedPath}\\", ""));
                    }
                }

                txtInput.Text = sb.ToString();
            }
        }

        private void btnOpenApiObjctsGenerate_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtOpenApiJsonPath.Text))
            {
                MessageBox.Show(Resources.NoOpiApiJson, Resources.Alert);
                return;
            }

            if (string.IsNullOrWhiteSpace(txtFolderObjectsPath.Text))
            {
                MessageBox.Show(Resources.NoFolderObjectsPath, Resources.Alert);
                return;
            }

            if (string.IsNullOrWhiteSpace(txtNamespace.Text))
            {
                MessageBox.Show(Resources.NoOpenapiNamespace, Resources.Alert);
                return;
            }

            try
            {
                var parser = new OpenApiParser(msg => txtOutput.Text += msg + Environment.NewLine);
                //parser.Parse(txtOpenApiJsonPath.Text, txtNamespace.Text, txtFolderObjectsPath.Text, chkOpenApiCarmelcase.Checked);
                txtOutput.Text = parser.MakeClasses(txtOpenApiJsonPath.Text, txtNamespace.Text, txtFolderObjectsPath.Text, chkOpenApiCarmelcase.Checked);

                var values = new string[] { txtOpenApiJsonPath.Text, txtNamespace.Text, txtFolderObjectsPath.Text, chkOpenApiCarmelcase.Checked.ToString() };

                File.WriteAllLines("OpenApiLastConfig.txt", values);
            }
            catch (Exception ex)
            {
                txtOutput.Text = ex.ToString();
            }

        }

        private void btnObjectsFolderSelect_Click(object sender, EventArgs e)
        {
            FolderBrowserDialog dlg = new()
            {
                Description = "Select the folder containing the objects",
                ShowNewFolderButton = false
            };
            if (dlg.ShowDialog() == DialogResult.OK)
            {
                txtFolderObjectsPath.Text = dlg.SelectedPath;
            }
        }

        private void btnOpenApiJsonSelect_Click(object sender, EventArgs e)
        {
            OpenFileDialog dlg = new()
            {
                Filter = "txt files (*.txt)|*.txt|Json files (*.json)|*.json",
                FilterIndex = 2
            };
            if (dlg.ShowDialog() == DialogResult.OK)
            {
                txtOpenApiJsonPath.Text = dlg.FileName;
            }
        }

        private void btnLoadDll_Click(object sender, EventArgs e)
        {
            cbDllNamespaces.Items.Clear();
            if (string.IsNullOrWhiteSpace(txtDllFile.Text))
            {
                OpenFileDialog dlg = new OpenFileDialog
                {
                    Filter = "DLL files (*.dll)|*.dll",
                    FilterIndex = 1
                };
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    txtDllFile.Text = dlg.FileName;
                }
            }

            if (!string.IsNullOrWhiteSpace(txtDllFile.Text))
            {
                var parser = new DLLParser(msg => txtOutput.Text += msg + Environment.NewLine);
                var namespaces = parser.GetAllNamespacesInAssembly(txtDllFile.Text);
                cbDllNamespaces.Items.AddRange(namespaces.ToArray());
            }
        }

        private void cbDllNamespaces_SelectedIndexChanged(object sender, EventArgs e)
        {
            ComboBox comboBox = (ComboBox)sender;

            string ns = comboBox.SelectedItem.ToString();

            if (!string.IsNullOrEmpty(ns))
            {
                MessageBox.Show($"Selected namespace: {ns}");
                txtDllSelectNamespace.Text = ns;
            }
        }

        private void btnDllParserEntitisMap_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtDllFile.Text))
            {
                MessageBox.Show(Resources.NoDllFilePath, Resources.Alert);
                return;
            }

            if (string.IsNullOrWhiteSpace(txtDllSelectNamespace.Text))
            {
                MessageBox.Show(Resources.NoDllNamespace, Resources.Alert);
                return;
            }

            var parser = new DLLParser(msg => txtOutput.Text += msg + Environment.NewLine);
            txtOutput.Text = parser.ToEntityMapClass(txtDllFile.Text, txtDllSelectNamespace.Text, txtDllRemoveFromObjectName.Text, chkDllToLower.Checked);
        }

        private void btnOpenapilastConfig_Click(object sender, EventArgs e)
        {
            if (File.Exists("OpenApiLastConfig.txt"))
            {
                var values = File.ReadAllLines("OpenApiLastConfig.txt");
                if (values.Length >= 4)
                {
                    txtOpenApiJsonPath.Text = values[0];
                    txtNamespace.Text = values[1];
                    txtFolderObjectsPath.Text = values[2];
                    chkOpenApiCarmelcase.Checked = bool.Parse(values[3]);
                }
            }
        }

        private void btnOpenApiExtractJson_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtOpenApiJsonPath.Text))
            {
                MessageBox.Show(Resources.NoOpiApiJson, Resources.Alert);
                return;
            }


            try
            {
                var parser = new OpenApiParser(msg => txtOutput.Text += msg + Environment.NewLine);
                txtOutput.Text = parser.ExtractJson(txtOpenApiJsonPath.Text);
            }
            catch (Exception ex)
            {
                txtOutput.Text = ex.ToString();
            }
        }

        private void btnFileLoad_Click(object sender, EventArgs e)
        {
            OpenFileDialog dlg = new OpenFileDialog
            {
                Filter = "All files (*.*)|*.*",
                FilterIndex = 1
            };

            if (dlg.ShowDialog() == DialogResult.OK)
            {
                txtFileLoad.Text = dlg.FileName;

                if (File.Exists(txtFileLoad.Text))
                {
                    txtInput.Text = File.ReadAllText(txtFileLoad.Text);
                }
            }
        }
    }
}
