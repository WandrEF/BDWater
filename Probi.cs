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
    public partial class Probi : Form
    {
        private string connectionString = "Database=localhost:C:\\BD_2\\BDWATERR;User=SYSDBA;Password=masterkey;Dialect=3;Charset=UTF8;";

        public Probi()
        {
            InitializeComponent();
        }

        private void Probi_Load(object sender, EventArgs e)
        {
            try
            {
                using (FbConnection connection = new FbConnection(connectionString))
                {
                    connection.Open();

                    string query = @"
SELECT 
    wqi.INDICATOR_ID as IndicatorID,
    d.DISTRICT_NAME as DistrictName,
    ws.LOCATION_DESCRIPTION as Location,
    wqi.MINERALIZATION as Mineralization,
    wqi.ELECTRICAL_CONDUCTIVITY as ElectricalConductivity,
    wqi.HARDNESS as Hardness,
    wqi.TURBIDITY as Turbidity,
    wqi.IRON as Iron,
    wqi.PH_LEVEL as PHLevel,
    wqi.CHLORINE as Chlorine,
    wqi.NITRATES as Nitrates
FROM WATER_QUALITY_INDICATORS wqi
INNER JOIN WATER_SAMPLES ws ON wqi.SAMPLE_ID = ws.SAMPLE_ID
INNER JOIN DISTRICTS d ON ws.DISTRICT_ID = d.DISTRICT_ID
ORDER BY d.DISTRICT_NAME, wqi.INDICATOR_ID";

                    using (FbCommand command = new FbCommand(query, connection))
                    {
                        using (FbDataAdapter adapter = new FbDataAdapter(command))
                        {
                            DataTable dataTable = new DataTable();
                            adapter.Fill(dataTable);

                            // Очистка существующих строк
                            dataGridView1.Rows.Clear();

                            foreach (DataRow row in dataTable.Rows)
                            {
                                int rowIndex = dataGridView1.Rows.Add();
                                dataGridView1.Rows[rowIndex].Cells["Column1"].Value = row["IndicatorID"];              // ID показателя
                                dataGridView1.Rows[rowIndex].Cells["Column2"].Value = row["DistrictName"];            // Название района
                                dataGridView1.Rows[rowIndex].Cells["Column3"].Value = row["Location"];                // Локация
                                dataGridView1.Rows[rowIndex].Cells["Column4"].Value = row["Mineralization"];          // Минерализация
                                dataGridView1.Rows[rowIndex].Cells["Column5"].Value = row["ElectricalConductivity"];  // Электропроводность
                                dataGridView1.Rows[rowIndex].Cells["Column6"].Value = row["Hardness"];                // Жесткость
                                dataGridView1.Rows[rowIndex].Cells["Column7"].Value = row["Turbidity"];               // Мутность
                                dataGridView1.Rows[rowIndex].Cells["Column8"].Value = row["Iron"];                   // Железо
                                dataGridView1.Rows[rowIndex].Cells["Column9"].Value = row["PHLevel"];                // pH
                                dataGridView1.Rows[rowIndex].Cells["Column10"].Value = row["Chlorine"];              // Хлор
                                dataGridView1.Rows[rowIndex].Cells["Column11"].Value = row["Nitrates"];              // Нитраты
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке данных: {ex.Message}", "Ошибка",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void button3_Click(object sender, EventArgs e)
        {
            watqualindAdd wt = new watqualindAdd();
            wt.ShowDialog(this);
        }

        private void button1_Click(object sender, EventArgs e)
        {
            try
            {
                // Проверяем, что есть выделенная строка в DataGridView
                if (dataGridView1.CurrentRow == null || dataGridView1.CurrentRow.IsNewRow)
                {
                    MessageBox.Show("Выберите запись для удаления!", "Информация",
                                  MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                // Получаем ID записи из выделенной строки
                if (dataGridView1.CurrentRow.Cells["Column1"].Value == null)
                {
                    MessageBox.Show("Не удалось получить ID записи!", "Ошибка",
                                  MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                int indicatorId = Convert.ToInt32(dataGridView1.CurrentRow.Cells["Column1"].Value);

                // Получаем дополнительную информацию о записи для подтверждения
                string additionalInfo = GetRecordInfoForConfirmation(indicatorId);

                // Подтверждение удаления
                DialogResult result = MessageBox.Show(
                    $"Вы уверены, что хотите удалить запись?",
                    "Подтверждение удаления",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question,
                    MessageBoxDefaultButton.Button2);

                if (result == DialogResult.Yes)
                {
                    // Удаляем запись из базы данных
                    DeleteWaterQualityIndicator(indicatorId);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при удалении записи: {ex.Message}", "Ошибка",
                               MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private string GetRecordInfoForConfirmation(int indicatorId)
        {
            try
            {
                using (FbConnection connection = new FbConnection(connectionString))
                {
                    connection.Open();

                    string query = @"SELECT wqi.PH_LEVEL, wqi.MINERALIZATION, d.DISTRICT_NAME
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
                                string phLevel = reader["PH_LEVEL"] != DBNull.Value ?
                                               reader["PH_LEVEL"].ToString() : "N/A";
                                string mineralization = reader["MINERALIZATION"] != DBNull.Value ?
                                                      reader["MINERALIZATION"].ToString() : "N/A";
                                string districtName = reader["DISTRICT_NAME"].ToString();

                                return $"\nРайон: {districtName}\npH: {phLevel}\nМинерализация: {mineralization}";
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при получении информации о записи: {ex.Message}");
            }

            return "";
        }

        private void DeleteWaterQualityIndicator(int indicatorId)
        {
            using (FbConnection connection = new FbConnection(connectionString))
            {
                connection.Open();

                string query = "DELETE FROM WATER_QUALITY_INDICATORS WHERE INDICATOR_ID = @IndicatorId";

                using (FbCommand command = new FbCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@IndicatorId", indicatorId);

                    int rowsAffected = command.ExecuteNonQuery();

                    if (rowsAffected > 0)
                    {
                        MessageBox.Show("Запись успешно удалена!", "Успех",
                                      MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    else
                    {
                        MessageBox.Show("Запись не найдена!", "Ошибка",
                                      MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void button2_Click(object sender, EventArgs e)
        {
            try
            {
                // Проверяем, что есть выделенная строка в DataGridView
                if (dataGridView1.CurrentRow == null || dataGridView1.CurrentRow.IsNewRow)
                {
                    MessageBox.Show("Выберите запись для редактирования!", "Информация",
                                  MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                // Получаем ID записи из выделенной строки
                if (dataGridView1.CurrentRow.Cells["Column1"].Value == null)
                {
                    MessageBox.Show("Не удалось получить ID записи!", "Ошибка",
                                  MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                int indicatorId = Convert.ToInt32(dataGridView1.CurrentRow.Cells["Column1"].Value);

                // Создаем и показываем форму редактирования
                watqualindRed wtr = new watqualindRed();

                // Передаем данные в форму редактирования
                wtr.SetIndicatorData(indicatorId);

                // Показываем форму как диалог
                DialogResult result = wtr.ShowDialog(this);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при открытии формы редактирования: {ex.Message}", "Ошибка",
                               MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
