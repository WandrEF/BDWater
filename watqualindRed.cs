using FirebirdSql.Data.FirebirdClient;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace BDWater
{
    public partial class watqualindRed : Form
    {
        private int currentIndicatorId;
        private int currentSampleId;
        private int currentDistrictId;
        private string connectionString = "Database=localhost:C:\\BD_2\\BDWATERR;User=SYSDBA;Password=masterkey;Dialect=3;Charset=UTF8;";

        public watqualindRed()
        {
            InitializeComponent();
        }

        // Метод для установки данных показателя качества воды
        public void SetIndicatorData(int indicatorId)
        {
            currentIndicatorId = indicatorId;
            LoadIndicatorData(indicatorId);
        }

        private void LoadIndicatorData(int indicatorId)
        {
            try
            {
                using (FbConnection connection = new FbConnection(connectionString))
                {
                    connection.Open();

                    string query = @"SELECT 
                            wqi.INDICATOR_ID,
                            wqi.SAMPLE_ID,
                            wqi.MINERALIZATION,
                            wqi.ELECTRICAL_CONDUCTIVITY,
                            wqi.HARDNESS,
                            wqi.TURBIDITY,
                            wqi.IRON,
                            wqi.PH_LEVEL,
                            wqi.CHLORINE,
                            wqi.NITRATES,
                            ws.DISTRICT_ID,
                            ws.LOCATION_DESCRIPTION,
                            d.DISTRICT_NAME
                        FROM WATER_QUALITY_INDICATORS wqi
                        INNER JOIN WATER_SAMPLES ws ON wqi.SAMPLE_ID = ws.SAMPLE_ID
                        INNER JOIN DISTRICTS d ON ws.DISTRICT_ID = d.DISTRICT_ID
                        WHERE wqi.INDICATOR_ID = @IndicatorId";

                    using (FbCommand command = new FbCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@IndicatorId", indicatorId);

                        using (FbDataReader reader = command.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                currentSampleId = reader.GetInt32(reader.GetOrdinal("SAMPLE_ID"));
                                currentDistrictId = reader.GetInt32(reader.GetOrdinal("DISTRICT_ID"));

                                // Загружаем данные в комбобоксы
                                LoadDistrictsToComboBox();
                                LoadLocationDescriptionsToComboBox();

                                // Устанавливаем выбранные значения
                                comboBox1.SelectedValue = currentDistrictId;
                                comboBox2.Text = reader["LOCATION_DESCRIPTION"].ToString();

                                // Заполняем текстовые поля с правильным форматированием
                                textBox2.Text = FormatDecimalValue(reader["MINERALIZATION"]);
                                textBox3.Text = FormatDecimalValue(reader["ELECTRICAL_CONDUCTIVITY"]);
                                textBox4.Text = FormatDecimalValue(reader["HARDNESS"]);
                                textBox5.Text = FormatDecimalValue(reader["TURBIDITY"]);
                                textBox6.Text = FormatDecimalValue(reader["IRON"]);
                                textBox7.Text = FormatDecimalValue(reader["PH_LEVEL"]);
                                textBox8.Text = FormatDecimalValue(reader["CHLORINE"]);
                                textBox9.Text = FormatDecimalValue(reader["NITRATES"]);

                                // Устанавливаем заголовок формы
                                this.Text = $"Редактирование записи (ID: {indicatorId})";
                            }
                            else
                            {
                                MessageBox.Show("Запись не найдена!", "Ошибка",
                                              MessageBoxButtons.OK, MessageBoxIcon.Error);
                                this.Close();
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке данных: {ex.Message}", "Ошибка",
                               MessageBoxButtons.OK, MessageBoxIcon.Error);
                this.Close();
            }
        }

        // Метод для форматирования decimal значений с запятой
        private string FormatDecimalValue(object value)
        {
            if (value == DBNull.Value || value == null)
                return "";

            if (value is decimal decimalValue)
            {
                // Форматируем с запятой как разделителем
                return decimalValue.ToString(CultureInfo.GetCultureInfo("ru-RU"));
            }

            return value.ToString();
        }

        private void LoadDistrictsToComboBox()
        {
            using (FbConnection connection = new FbConnection(connectionString))
            {
                connection.Open();

                string query = @"SELECT DISTRICT_ID, DISTRICT_NAME 
                           FROM DISTRICTS 
                           ORDER BY DISTRICT_NAME";

                using (FbCommand command = new FbCommand(query, connection))
                {
                    using (FbDataAdapter adapter = new FbDataAdapter(command))
                    {
                        DataTable dataTable = new DataTable();
                        adapter.Fill(dataTable);

                        comboBox1.DataSource = dataTable;
                        comboBox1.DisplayMember = "DISTRICT_NAME";
                        comboBox1.ValueMember = "DISTRICT_ID";
                    }
                }
            }
        }

        private void LoadLocationDescriptionsToComboBox()
        {
            using (FbConnection connection = new FbConnection(connectionString))
            {
                connection.Open();

                string query = @"SELECT DISTINCT LOCATION_DESCRIPTION 
                           FROM WATER_SAMPLES 
                           WHERE LOCATION_DESCRIPTION IS NOT NULL 
                           AND LOCATION_DESCRIPTION != ''
                           ORDER BY LOCATION_DESCRIPTION";

                using (FbCommand command = new FbCommand(query, connection))
                {
                    using (FbDataReader reader = command.ExecuteReader())
                    {
                        comboBox2.Items.Clear();

                        while (reader.Read())
                        {
                            string locationDescription = reader["LOCATION_DESCRIPTION"].ToString();
                            comboBox2.Items.Add(locationDescription);
                        }
                    }
                }
            }
        }

        // Кнопка сохранения изменений
        private void button1_Click(object sender, EventArgs e)
        {
            try
            {
                // Проверка заполнения полей
                if (!ValidateInputs())
                    return;

                // Обновляем запись в базе данных
                UpdateWaterQualityIndicator();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении изменений: {ex.Message}", "Ошибка",
                               MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private bool ValidateInputs()
        {
            // Проверка выбора района
            if (comboBox1.SelectedItem == null)
            {
                MessageBox.Show("Выберите район!", "Ошибка",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                comboBox1.Focus();
                return false;
            }

            // Проверка выбора адреса
            if (string.IsNullOrWhiteSpace(comboBox2.Text))
            {
                MessageBox.Show("Введите адрес!", "Ошибка",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                comboBox2.Focus();
                return false;
            }

            // Проверка числовых полей с поддержкой и точки, и запятой
            if (!IsValidDecimal(textBox2.Text, out _))
            {
                MessageBox.Show("Введите корректное значение минерализации!", "Ошибка",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                textBox2.Focus();
                return false;
            }

            if (!IsValidDecimal(textBox3.Text, out _))
            {
                MessageBox.Show("Введите корректное значение электрической проводимости!", "Ошибка",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                textBox3.Focus();
                return false;
            }

            if (!IsValidDecimal(textBox4.Text, out _))
            {
                MessageBox.Show("Введите корректное значение жесткости!", "Ошибка",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                textBox4.Focus();
                return false;
            }

            if (!IsValidDecimal(textBox5.Text, out _))
            {
                MessageBox.Show("Введите корректное значение помутнения!", "Ошибка",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                textBox5.Focus();
                return false;
            }

            if (!IsValidDecimal(textBox6.Text, out _))
            {
                MessageBox.Show("Введите корректное значение железа!", "Ошибка",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                textBox6.Focus();
                return false;
            }

            if (!IsValidDecimal(textBox7.Text, out decimal phLevel) || phLevel < 0 || phLevel > 14)
            {
                MessageBox.Show("Введите корректное значение pH (0-14)!", "Ошибка",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                textBox7.Focus();
                return false;
            }

            if (!IsValidDecimal(textBox8.Text, out _))
            {
                MessageBox.Show("Введите корректное значение хлора!", "Ошибка",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                textBox8.Focus();
                return false;
            }

            if (!IsValidDecimal(textBox9.Text, out _))
            {
                MessageBox.Show("Введите корректное значение нитратов!", "Ошибка",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                textBox9.Focus();
                return false;
            }

            return true;
        }

        // Универсальный метод проверки decimal с поддержкой разных разделителей
        private bool IsValidDecimal(string value, out decimal result)
        {
            result = 0;

            if (string.IsNullOrWhiteSpace(value))
                return false;

            // Поддерживаем и точку, и запятую как разделители
            string normalizedValue = value.Replace(",", ".");

            return decimal.TryParse(normalizedValue, NumberStyles.Any, CultureInfo.InvariantCulture, out result) && result >= 0;
        }

        private void UpdateWaterQualityIndicator()
        {
            using (FbConnection connection = new FbConnection(connectionString))
            {
                connection.Open();

                using (FbTransaction transaction = connection.BeginTransaction())
                {
                    try
                    {
                        // Получаем новый DISTRICT_ID из ComboBox1
                        int newDistrictId = (int)comboBox1.SelectedValue;
                        string locationDescription = comboBox2.Text;

                        // Обновляем запись в WATER_SAMPLES если изменился район или адрес
                        if (newDistrictId != currentDistrictId || locationDescription != comboBox2.Text)
                        {
                            UpdateWaterSample(newDistrictId, locationDescription, connection, transaction);
                        }

                        // Обновляем запись в WATER_QUALITY_INDICATORS
                        string updateQuery = @"UPDATE WATER_QUALITY_INDICATORS 
                                     SET MINERALIZATION = @Mineralization,
                                         ELECTRICAL_CONDUCTIVITY = @ElectricalConductivity,
                                         HARDNESS = @Hardness,
                                         TURBIDITY = @Turbidity,
                                         IRON = @Iron,
                                         PH_LEVEL = @PhLevel,
                                         CHLORINE = @Chlorine,
                                         NITRATES = @Nitrates
                                     WHERE INDICATOR_ID = @IndicatorId";

                        using (FbCommand command = new FbCommand(updateQuery, connection, transaction))
                        {
                            // Используем оригинальные строковые значения вместо парсинга
                            command.Parameters.AddWithValue("@Mineralization", GetDecimalValue(textBox2.Text));
                            command.Parameters.AddWithValue("@ElectricalConductivity", GetDecimalValue(textBox3.Text));
                            command.Parameters.AddWithValue("@Hardness", GetDecimalValue(textBox4.Text));
                            command.Parameters.AddWithValue("@Turbidity", GetDecimalValue(textBox5.Text));
                            command.Parameters.AddWithValue("@Iron", GetDecimalValue(textBox6.Text));
                            command.Parameters.AddWithValue("@PhLevel", GetDecimalValue(textBox7.Text));
                            command.Parameters.AddWithValue("@Chlorine", GetDecimalValue(textBox8.Text));
                            command.Parameters.AddWithValue("@Nitrates", GetDecimalValue(textBox9.Text));
                            command.Parameters.AddWithValue("@IndicatorId", currentIndicatorId);

                            int rowsAffected = command.ExecuteNonQuery();

                            if (rowsAffected > 0)
                            {
                                transaction.Commit();
                                MessageBox.Show("Данные успешно обновлены!", "Успех",
                                              MessageBoxButtons.OK, MessageBoxIcon.Information);
                                this.DialogResult = DialogResult.OK;
                                this.Close();
                            }
                            else
                            {
                                transaction.Rollback();
                                MessageBox.Show("Не удалось обновить данные!", "Ошибка",
                                              MessageBoxButtons.OK, MessageBoxIcon.Error);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        throw new Exception($"Ошибка при обновлении данных: {ex.Message}");
                    }
                }
            }
        }

        // Метод для корректного преобразования строки в decimal с сохранением формата
        private object GetDecimalValue(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return DBNull.Value;

            // Заменяем запятую на точку для корректного сохранения в БД
            value = value.Replace(",", ".");

            if (decimal.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal result))
                return result;

            return DBNull.Value;
        }

        private void UpdateWaterSample(int districtId, string locationDescription, FbConnection connection, FbTransaction transaction)
        {
            string updateSampleQuery = @"UPDATE WATER_SAMPLES 
                                   SET DISTRICT_ID = @DistrictId,
                                       LOCATION_DESCRIPTION = @LocationDescription
                                   WHERE SAMPLE_ID = @SampleId";

            using (FbCommand command = new FbCommand(updateSampleQuery, connection, transaction))
            {
                command.Parameters.AddWithValue("@DistrictId", districtId);
                command.Parameters.AddWithValue("@LocationDescription", locationDescription);
                command.Parameters.AddWithValue("@SampleId", currentSampleId);

                command.ExecuteNonQuery();
            }
        }

        private void watqualindRed_Load(object sender, EventArgs e)
        {

        }
    }
}
