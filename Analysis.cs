using FirebirdSql.Data.FirebirdClient;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using OfficeOpenXml;
using OfficeOpenXml.Drawing.Chart;

namespace BDWater
{
    public partial class Analysis : Form
    {
        private string connectionString = "Database=localhost:C:\\BD_2\\BDWATERR;User=SYSDBA;Password=masterkey;Dialect=3;Charset=UTF8;";

        public Analysis()
        {
            InitializeComponent();
        }

        private void Analysis_Load(object sender, EventArgs e)
        {
            try
            {
                // Создаем список показателей
                List<string> indicators = new List<string>
    {
        "Минерализация",
        "Электрическая проводимость",
        "Жесткость",
        "Помутнение",
        "Железо",
        "Уровень Ph",
        "Хлор",
        "Нитраты"
    };

                // Очищаем ComboBox и добавляем элементы
                comboBox1.Items.Clear();
                comboBox1.Items.AddRange(indicators.ToArray());

                // Устанавливаем первый элемент как выбранный по умолчанию (опционально)
                if (comboBox1.Items.Count > 0)
                {
                    comboBox1.SelectedIndex = 0;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке списка показателей: {ex.Message}", "Ошибка",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            try
            {
                using (FbConnection connection = new FbConnection(connectionString))
                {
                    connection.Open();

                    string query = @"
SELECT 
    DISTRICT_NAME
FROM DISTRICTS 
ORDER BY DISTRICT_NAME";

                    using (FbCommand command = new FbCommand(query, connection))
                    {
                        using (FbDataReader reader = command.ExecuteReader())
                        {
                            // Очищаем ComboBox
                            comboBox2.Items.Clear();

                            // Читаем данные и добавляем в ComboBox
                            while (reader.Read())
                            {
                                string districtName = reader.GetString(reader.GetOrdinal("DISTRICT_NAME"));
                                comboBox2.Items.Add(districtName);
                            }

                            // Устанавливаем первый элемент как выбранный по умолчанию
                            if (comboBox2.Items.Count > 0)
                            {
                                comboBox2.SelectedIndex = 0;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке списка районов: {ex.Message}", "Ошибка",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }



        private void CalculateStatistics()
        {
            try
            {
                // Проверяем, что все необходимые данные выбраны
                if (comboBox1.SelectedItem == null)
                {
                    MessageBox.Show("Выберите параметр для анализа", "Внимание",
                                  MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (comboBox2.SelectedItem == null)
                {
                    MessageBox.Show("Выберите район для анализа", "Внимание",
                                  MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // Получаем выбранные значения
                string selectedParameter = comboBox1.SelectedItem.ToString();
                string selectedDistrict = comboBox2.SelectedItem.ToString();
                DateTime startDate = dateTimePicker1.Value;
                DateTime endDate = dateTimePicker2.Value;

                // Проверяем корректность периода
                if (startDate > endDate)
                {
                    MessageBox.Show("Дата начала периода не может быть больше даты окончания", "Ошибка",
                                  MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                // Преобразуем русские названия параметров в английские для процедуры
                string indicatorName = ConvertParameterToEnglish(selectedParameter);

                using (FbConnection connection = new FbConnection(connectionString))
                {
                    connection.Open();

                    using (FbCommand command = new FbCommand("CALCULATE_WATER_STATISTICS", connection))
                    {
                        command.CommandType = CommandType.StoredProcedure;

                        // Добавляем параметры для процедуры (ВСЕ 4 параметра)
                        command.Parameters.Add(new FbParameter("START_DATE", FbDbType.Date));
                        command.Parameters.Add(new FbParameter("END_DATE", FbDbType.Date));
                        command.Parameters.Add(new FbParameter("INDICATOR_NAME", FbDbType.VarChar));
                        command.Parameters.Add(new FbParameter("DISTRICT_NAME", FbDbType.VarChar)); // Добавляем параметр района

                        // Устанавливаем значения параметров
                        command.Parameters["START_DATE"].Value = startDate;
                        command.Parameters["END_DATE"].Value = endDate;
                        command.Parameters["INDICATOR_NAME"].Value = indicatorName;
                        command.Parameters["DISTRICT_NAME"].Value = selectedDistrict; // Передаем название района

                        using (FbDataReader reader = command.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                // Проверяем, есть ли данные (значения не NULL)
                                if (!reader.IsDBNull(reader.GetOrdinal("MIN_VALUE")))
                                {
                                    decimal minValue = reader.GetDecimal(reader.GetOrdinal("MIN_VALUE"));
                                    decimal maxValue = reader.GetDecimal(reader.GetOrdinal("MAX_VALUE"));
                                    decimal avgValue = reader.GetDecimal(reader.GetOrdinal("AVG_VALUE"));
                                    decimal medianValue = reader.GetDecimal(reader.GetOrdinal("MEDIAN_VALUE"));
                                    decimal stdDev = reader.GetDecimal(reader.GetOrdinal("STD_DEV"));

                                    // Записываем значения в Label
                                    label5.Text = $"Минимальное: {minValue:F2} {GetParameterUnit(selectedParameter)}";
                                    label6.Text = $"Максимальное: {maxValue:F2} {GetParameterUnit(selectedParameter)}";
                                    label7.Text = $"Среднее: {avgValue:F2} {GetParameterUnit(selectedParameter)}";
                                    label8.Text = $"Медиана: {medianValue:F2} {GetParameterUnit(selectedParameter)}";
                                    label9.Text = $"Станд. отклонение: {stdDev:F2} {GetParameterUnit(selectedParameter)}";
                                }
                                else
                                {
                                    ShowNoDataMessage(selectedParameter, selectedDistrict, startDate, endDate);
                                }
                            }
                            else
                            {
                                ShowNoDataMessage(selectedParameter, selectedDistrict, startDate, endDate);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при расчете статистики: {ex.Message}", "Ошибка",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);

                label5.Text = "Ошибка";
                label6.Text = "Ошибка";
                label7.Text = "Ошибка";
                label8.Text = "Ошибка";
                label9.Text = "Ошибка";
            }
        }

        private void ShowNoDataMessage(string selectedParameter, string selectedDistrict, DateTime startDate, DateTime endDate)
        {
            string message = $"Данные по параметру '{selectedParameter}' " +
                            $"в районе '{selectedDistrict}' " +
                            $"за период с {startDate:dd.MM.yyyy} по {endDate:dd.MM.yyyy} отсутствуют";

            label5.Text = "Нет данных";
            label6.Text = "Нет данных";
            label7.Text = "Нет данных";
            label8.Text = "Нет данных";
            label9.Text = "Нет данных";

            MessageBox.Show(message, "Информация",
                          MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        // Метод для преобразования русских названий в английские для процедуры
        private string ConvertParameterToEnglish(string russianParameter)
        {
            switch (russianParameter)
            {
                case "Минерализация":
                    return "mineralization";
                case "Электрическая проводимость":
                    return "electrical_conductivity";
                case "Жесткость":
                    return "hardness";
                case "Помутнение":
                    return "turbidity";
                case "Железо":
                    return "iron";
                case "Уровень Ph":
                    return "ph_level";
                case "Хлор":
                    return "chlorine";
                case "Нитраты":
                    return "nitrates";
                default:
                    return russianParameter.ToLower();
            }
        }

        // Метод для получения единиц измерения параметра
        private string GetParameterUnit(string parameter)
        {
            switch (parameter)
            {
                case "Минерализация":
                    return "мг/л";
                case "Электрическая проводимость":
                    return "мкСм/см";
                case "Жесткость":
                    return "мг-экв/л";
                case "Помутнение":
                    return "NTU";
                case "Железо":
                    return "мг/л";
                case "Уровень Ph":
                    return "";
                case "Хлор":
                    return "мг/л";
                case "Нитраты":
                    return "мг/л";
                default:
                    return "";
            }
        }

        private void button1_Click(object sender, EventArgs e)
        {
            CalculateStatistics();
        }

        private void button3_Click(object sender, EventArgs e)
        {
            try
            {
                SaveFileDialog saveFileDialog = new SaveFileDialog();
                saveFileDialog.Filter = "CSV files (*.csv)|*.csv";
                saveFileDialog.Title = "Сохранить данные в CSV";
                saveFileDialog.FileName = $"статистика_{DateTime.Now:yyyyMMdd_HHmmss}.csv";

                if (saveFileDialog.ShowDialog() == DialogResult.OK)
                {
                    ExportToCsv(saveFileDialog.FileName);
                    MessageBox.Show("Данные успешно экспортированы в CSV файл!", "Успех",
                                  MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при экспорте в CSV: {ex.Message}", "Ошибка",
                               MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ExportToCsv(string filePath)
        {
            using (StreamWriter writer = new StreamWriter(filePath, false, Encoding.UTF8))
            {
                // Записываем заголовок
                writer.WriteLine("Параметр;Район;Период с;Период по;Мин. значение;Макс. значение;Среднее значение;Медиана;Стандартное отклонение");

                // Получаем данные из элементов управления
                string parameter = comboBox1.SelectedItem?.ToString() ?? "Не выбран";
                string district = comboBox2.SelectedItem?.ToString() ?? "Не выбран";
                string periodFrom = dateTimePicker1.Value.ToString("dd.MM.yyyy");
                string periodTo = dateTimePicker2.Value.ToString("dd.MM.yyyy");
                string minValue = label5.Text;
                string maxValue = label6.Text;
                string avgValue = label7.Text;
                string median = label8.Text;
                string stdDev = label9.Text;

                // Записываем данные в CSV
                writer.WriteLine($"{parameter};{district};{periodFrom};{periodTo};{minValue};{maxValue};{avgValue};{median};{stdDev}");
            }
        }
    }
}
