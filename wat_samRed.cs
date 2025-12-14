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

namespace BDWater
{
    public partial class wat_samRed : Form
    {
        private int currentSampleId;
        private int currentDistrictId;
        private string connectionString = "Database=localhost:C:\\BD_2\\BDWATERR;User=SYSDBA;Password=masterkey;Dialect=3;Charset=UTF8;";

        public wat_samRed()
        {
            InitializeComponent();
        }

        // Метод для установки данных пробы воды
        public void SetSampleData(int sampleId)
        {
            currentSampleId = sampleId;
            LoadSampleData(sampleId);
        }

        private void LoadSampleData(int sampleId)
        {
            try
            {
                using (FbConnection connection = new FbConnection(connectionString))
                {
                    connection.Open();

                    string query = @"SELECT 
                                ws.SAMPLE_ID,
                                ws.DISTRICT_ID,
                                ws.SAMPLE_DATE,
                                ws.SAMPLE_TIME,
                                ws.LOCATION_DESCRIPTION,
                                d.DISTRICT_NAME
                            FROM WATER_SAMPLES ws
                            INNER JOIN DISTRICTS d ON ws.DISTRICT_ID = d.DISTRICT_ID
                            WHERE ws.SAMPLE_ID = @SampleId";

                    using (FbCommand command = new FbCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@SampleId", sampleId);

                        using (FbDataReader reader = command.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                currentDistrictId = reader.GetInt32(reader.GetOrdinal("DISTRICT_ID"));

                                // Загружаем данные в комбобоксы
                                LoadDistrictsToComboBox();
                                LoadLocationDescriptionsToComboBox();

                                // Устанавливаем выбранные значения
                                comboBox1.SelectedValue = currentDistrictId;
                                comboBox2.Text = reader["LOCATION_DESCRIPTION"].ToString();

                                // Заполняем дату и время
                                if (reader["SAMPLE_DATE"] != DBNull.Value)
                                {
                                    dateTimePicker1.Value = (DateTime)reader["SAMPLE_DATE"];
                                }

                                if (reader["SAMPLE_TIME"] != DBNull.Value)
                                {
                                    TimeSpan sampleTime = (TimeSpan)reader["SAMPLE_TIME"];
                                    textBox1.Text = sampleTime.ToString(@"hh\:mm\:ss");
                                }

                                // Устанавливаем заголовок формы
                                this.Text = $"Редактирование пробы воды (ID: {sampleId})";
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
                UpdateWaterSample();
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

            // Проверка ввода адреса
            if (string.IsNullOrWhiteSpace(comboBox2.Text))
            {
                MessageBox.Show("Введите адрес!", "Ошибка",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                comboBox2.Focus();
                return false;
            }

            // Проверка длины адреса
            if (comboBox2.Text.Length > 200)
            {
                MessageBox.Show("Адрес не должен превышать 200 символов!", "Ошибка",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                comboBox2.Focus();
                return false;
            }

            // Проверка ввода времени
            if (string.IsNullOrWhiteSpace(textBox1.Text))
            {
                MessageBox.Show("Введите время взятия пробы!", "Ошибка",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                textBox1.Focus();
                return false;
            }

            // Проверка формата времени
            if (!TimeSpan.TryParse(textBox1.Text, out TimeSpan sampleTime))
            {
                MessageBox.Show("Введите корректное время в формате ЧЧ:мм или ЧЧ:мм:сс!", "Ошибка",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                textBox1.Focus();
                return false;
            }

            return true;
        }

        private void UpdateWaterSample()
        {
            using (FbConnection connection = new FbConnection(connectionString))
            {
                connection.Open();

                string query = @"UPDATE WATER_SAMPLES 
                           SET DISTRICT_ID = @DistrictId,
                               SAMPLE_DATE = @SampleDate,
                               SAMPLE_TIME = @SampleTime,
                               LOCATION_DESCRIPTION = @LocationDescription
                           WHERE SAMPLE_ID = @SampleId";

                using (FbCommand command = new FbCommand(query, connection))
                {
                    // Параметры
                    command.Parameters.AddWithValue("@DistrictId", (int)comboBox1.SelectedValue);
                    command.Parameters.AddWithValue("@SampleDate", dateTimePicker1.Value.Date);
                    command.Parameters.AddWithValue("@SampleTime", TimeSpan.Parse(textBox1.Text));
                    command.Parameters.AddWithValue("@LocationDescription", comboBox2.Text);
                    command.Parameters.AddWithValue("@SampleId", currentSampleId);

                    int rowsAffected = command.ExecuteNonQuery();

                    if (rowsAffected > 0)
                    {
                        MessageBox.Show("Данные пробы воды успешно обновлены!", "Успех",
                                      MessageBoxButtons.OK, MessageBoxIcon.Information);
                        this.DialogResult = DialogResult.OK;
                        this.Close();
                    }
                    else
                    {
                        MessageBox.Show("Не удалось обновить данные!", "Ошибка",
                                      MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        // Кнопка отмены
        private void button2_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }

        // Обработка нажатия клавиши Enter в текстовых полях
        private void textBox1_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == (char)Keys.Enter)
            {
                button1_Click(sender, e);
                e.Handled = true;
            }
        }

        private void wat_samRed_Load(object sender, EventArgs e)
        {

        }
    }
}
