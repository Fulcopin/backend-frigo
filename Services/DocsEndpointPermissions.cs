using Microsoft.AspNetCore.Mvc.Controllers;

namespace FormBuilder.API.Services;

internal static class DocsEndpointPermissions
{
    private static readonly Dictionary<string, string[]> Rules = new(StringComparer.OrdinalIgnoreCase)
    {
        ["GET api/ActividadesProceso"] = ["actividades.ver", "formularios.llenar", "formularios.editar", "trazabilidad.configurar"],
        ["POST api/ActividadesProceso"] = ["actividades.editar"],
        ["PUT api/ActividadesProceso/{id:int}"] = ["actividades.editar"],
        ["DELETE api/ActividadesProceso/{id:int}"] = ["actividades.editar"],
        ["GET api/Alerts/active"] = ["alertas.ver", "firmas.ver"],
        ["GET api/Alerts/config"] = ["alertas.ver", "firmas.ver", "formularios.llenar", "formularios.editar", "plantillas.ver"],
        ["PUT api/Alerts/config"] = ["alertas.editar"],
        ["GET api/Alerts/config-plantillas"] = ["alertas.ver", "firmas.ver", "formularios.llenar", "formularios.editar", "plantillas.ver"],
        ["PUT api/Alerts/config-plantillas"] = ["alertas.editar"],
        ["DELETE api/Alerts/config-plantillas"] = ["alertas.editar"],
        ["PUT api/Alerts/mark-read/{alertId}"] = ["alertas.ver", "firmas.ver"],
        ["POST api/Alerts/test"] = ["alertas.editar"],
        ["POST api/Alerts/trigger-summary"] = ["alertas.editar"],
        ["GET api/Alerts/history"] = ["alertas.ver"],
        ["GET api/Alerts/stats"] = ["alertas.ver"],
        ["POST api/Alerts/manual"] = ["alertas.editar"],
        ["POST api/Alerts/send-form"] = ["formularios.enviar"],
        ["GET api/BloquesReutilizables"] = ["plantillas.ver", "plantillas.crear", "plantillas.editar"],
        ["GET api/BloquesReutilizables/{id:int}"] = ["plantillas.ver", "plantillas.crear", "plantillas.editar"],
        ["POST api/BloquesReutilizables"] = ["plantillas.editar", "plantillas.crear"],
        ["DELETE api/BloquesReutilizables/{id:int}"] = ["plantillas.editar", "plantillas.crear"],
        ["GET api/CatalogoFirmas"] = 
            ["firmas.ver", "firmas.personal", "formularios.llenar", "formularios.editar", "plantillas.crear", "plantillas.editar", "firmas.auditoria", "alertas.ver"],
        ["GET api/CatalogoFirmas/{id}"] = ["firmas.personal", "firmas.firmar", "formularios.llenar", "formularios.editar", "firmas.auditoria"],
        ["POST api/CatalogoFirmas"] = ["firmas.gestionar"],
        ["PUT api/CatalogoFirmas/{id}"] = ["firmas.gestionar"],
        ["DELETE api/CatalogoFirmas/{id}"] = ["firmas.gestionar"],
        ["GET api/CatalogoFirmas/by-email/{email}"] = ["firmas.personal", "firmas.firmar", "formularios.llenar", "formularios.editar", "firmas.auditoria"],
        ["GET api/CatalogoFirmas/by-nombre/{nombre}"] = ["firmas.personal", "firmas.firmar", "formularios.llenar", "formularios.editar", "firmas.auditoria"],
        ["POST api/CatalogoFirmas/guardar-firma"] = ["firmas.personal_guardar", "firmas.gestionar"],
        ["POST api/CatalogoFirmas/set-pin"] = ["firmas.personal_guardar", "firmas.gestionar"],
        ["POST api/CatalogoFirmas/verify-pin"] = ["firmas.personal", "firmas.firmar", "formularios.llenar", "formularios.editar", "firmas.auditoria"],
        ["GET api/ConfiguracionHorarios"] = ["formularios.llenar", "formularios.editar", "alertas.ver"],
        ["PUT api/ConfiguracionHorarios"] = ["alertas.editar"],
        ["GET api/ConfiguracionReportes"] = ["formularios.ver", "formularios.diarios", "trazabilidad.configurar", "trazabilidad.ver", "plantillas.ver"],
        ["GET api/ConfiguracionReportes/template/{templateId:int}"] = ["formularios.ver", "formularios.diarios", "trazabilidad.configurar", "trazabilidad.ver", "plantillas.ver"],
        ["PUT api/ConfiguracionReportes"] = ["trazabilidad.editar"],
        ["DELETE api/ConfiguracionReportes/template/{templateId:int}"] = ["trazabilidad.editar"],
        ["GET api/ConsultasPlan"] = ["plan.ver"],
        ["PUT api/ConsultasPlan"] = ["plan.editar"],
        ["POST api/ConsultasPlan/importar"] = ["plan.editar"],
        ["DELETE api/ConsultasPlan"] = ["plan.editar"],
        ["GET api/Consumptions/all-form-data"] = ["consumos.ver"],
        ["GET api/Consumptions/all-sections-data"] = ["consumos.ver"],
        ["GET api/Consumptions/consolidated"] = ["consumos.ver"],
        ["GET api/Consumptions/by-product/{productName}"] = ["consumos.ver"],
        ["GET api/Consumptions/by-area/{area}"] = ["consumos.ver"],
        ["GET api/Consumptions/products"] = ["consumos.ver"],
        ["GET api/Consumptions/areas"] = ["consumos.ver"],
        ["GET api/Consumptions/stats"] = ["consumos.ver"],
        ["GET api/Consumptions/export/excel"] = ["consumos.exportar"],
        ["POST api/Consumptions/compare"] = ["consumos.ver"],
        ["POST api/Consumptions/export-sections/excel"] = ["consumos.exportar"],
        ["GET api/CostosProducto"] = ["costos.ver"],
        ["PUT api/CostosProducto"] = ["costos.editar"],
        ["PUT api/CostosProducto/bulk"] = ["costos.editar"],
        ["DELETE api/CostosProducto/{id}"] = ["costos.editar"],
        ["GET api/DocumentosManuales"] = ["documentos.ver"],
        ["GET api/DocumentosManuales/areas"] = ["documentos.ver"],
        ["POST api/DocumentosManuales"] = ["documentos.crear"],
        ["PUT api/DocumentosManuales/{id}"] = ["documentos.editar"],
        ["DELETE api/DocumentosManuales/{id}"] = ["documentos.eliminar"],
        ["GET api/Cumplimiento"] = ["cumplimiento.ver"],
        ["GET api/Cumplimiento/formatos"] = ["cumplimiento.ver"],
        ["GET api/DiagnosticoPlantillas"] = ["plantillas.diagnostico"],
        ["POST api/DiagnosticoPlantillas/aplicar"] = ["plantillas.diagnostico"],
        ["GET api/FilledForms"] = 
            ["formularios.ver", "formularios.llenar", "formularios.editar", "formularios.editar_rapido", "formularios.diarios", "firmas.ver", "firmas.auditoria", "trazabilidad.ver", "trazabilidad.configurar", "balance.ver", "lotes.resumen", "lotes.ver", "clasificacion.ver", "recorrido.ver", "plan.ver", "costos.ver", "personal.ver", "erp.ver", "consumos.ver", "indicadores.ver"],
        ["GET api/FilledForms/list"] = 
            ["formularios.ver", "formularios.llenar", "formularios.editar", "formularios.editar_rapido", "formularios.diarios", "firmas.ver", "firmas.auditoria", "trazabilidad.ver", "trazabilidad.configurar", "balance.ver", "lotes.resumen", "lotes.ver", "clasificacion.ver", "recorrido.ver", "plan.ver", "costos.ver", "personal.ver", "erp.ver", "consumos.ver", "indicadores.ver"],
        ["GET api/FilledForms/buscar"] = 
            ["formularios.ver", "formularios.llenar", "formularios.editar", "formularios.editar_rapido", "formularios.diarios", "firmas.ver", "firmas.auditoria", "trazabilidad.ver", "trazabilidad.configurar", "balance.ver", "lotes.resumen", "lotes.ver", "clasificacion.ver", "recorrido.ver", "plan.ver", "costos.ver", "personal.ver", "erp.ver", "consumos.ver", "indicadores.ver"],
        ["GET api/FilledForms/codigos-en-uso"] = ["formularios.llenar", "formularios.editar", "plantillas.ver", "documentos.ver", "trazabilidad.configurar"],
        ["GET api/FilledForms/{id}/simple"] = 
            ["formularios.ver", "formularios.llenar", "formularios.editar", "formularios.editar_rapido", "formularios.diarios", "firmas.ver", "firmas.auditoria", "trazabilidad.ver", "trazabilidad.configurar", "balance.ver", "lotes.resumen", "lotes.ver", "clasificacion.ver", "recorrido.ver", "plan.ver", "costos.ver", "personal.ver", "erp.ver", "consumos.ver", "indicadores.ver"],
        ["GET api/FilledForms/lista"] = 
            ["formularios.ver", "formularios.llenar", "formularios.editar", "formularios.editar_rapido", "formularios.diarios", "firmas.ver", "firmas.auditoria", "trazabilidad.ver", "trazabilidad.configurar", "balance.ver", "lotes.resumen", "lotes.ver", "clasificacion.ver", "recorrido.ver", "plan.ver", "costos.ver", "personal.ver", "erp.ver", "consumos.ver", "indicadores.ver"],
        ["GET api/FilledForms/erp-report"] = ["erp.ver", "erp.exportar"],
        ["GET api/FilledForms/{id}"] = 
            ["formularios.ver", "formularios.llenar", "formularios.editar", "formularios.editar_rapido", "formularios.diarios", "firmas.ver", "firmas.auditoria", "trazabilidad.ver", "trazabilidad.configurar", "balance.ver", "lotes.resumen", "lotes.ver", "clasificacion.ver", "recorrido.ver", "plan.ver", "costos.ver", "personal.ver", "erp.ver", "consumos.ver", "indicadores.ver"],
        ["GET api/FilledForms/{id}/edit"] = ["formularios.editar", "formularios.llenar"],
        ["POST api/FilledForms"] = ["formularios.crear"],
        ["PUT api/FilledForms/{id}"] = ["formularios.editar"],
        ["PATCH api/FilledForms/{id}/autosave"] = ["formularios.editar"],
        ["GET api/FilledForms/{id}/cambios"] = ["formularios.cambios"],
        ["DELETE api/FilledForms/{id}"] = ["formularios.eliminar"],
        ["GET api/FilledForms/{id}/with-template"] = 
            ["formularios.ver", "formularios.llenar", "formularios.editar", "formularios.editar_rapido", "formularios.diarios", "firmas.ver", "firmas.auditoria", "trazabilidad.ver", "trazabilidad.configurar", "balance.ver", "lotes.resumen", "lotes.ver", "clasificacion.ver", "recorrido.ver", "plan.ver", "costos.ver", "personal.ver", "erp.ver", "consumos.ver", "indicadores.ver"],
        ["POST api/FilledForms/export-multiple"] = ["formularios.exportar"],
        ["GET api/FilledForms/export-by-template/{templateId}"] = ["formularios.exportar"],
        ["GET api/FilledForms/export-by-date-range"] = ["formularios.exportar"],
        ["POST api/FirmasCelda/firmar"] = ["firmas.firmar"],
        ["POST api/FirmasCelda/firmar-documento"] = ["firmas.firmar"],
        ["GET api/FirmasCelda/{codigo}"] = ["firmas.ver", "firmas.personal", "formularios.llenar", "formularios.editar", "formularios.ver"],
        ["GET api/FirmasCelda"] = ["firmas.ver", "firmas.personal", "formularios.llenar", "formularios.editar", "formularios.ver"],
        ["POST api/FirmasCelda/{codigo}/anular"] = ["firmas.gestionar"],
        ["GET api/FormDrafts/con-datos"] = 
            ["borradores.ver", "formularios.llenar", "trazabilidad.ver", "trazabilidad.configurar", "lotes.resumen", "recorrido.ver", "personal.ver", "plantillas.ver"],
        ["GET api/FormDrafts/pendientes"] = ["borradores.pendientes"],
        ["GET api/FormDrafts"] = ["borradores.pendientes"],
        ["GET api/FormDrafts/my/{userName}"] = ["borradores.ver", "formularios.llenar", "borradores.guardar"],
        ["GET api/FormDrafts/{id}"] = ["borradores.ver", "formularios.llenar", "borradores.guardar"],
        ["POST api/FormDrafts"] = ["borradores.guardar"],
        ["PUT api/FormDrafts/{id}"] = ["borradores.guardar"],
        ["DELETE api/FormDrafts/{id}"] = ["borradores.eliminar"],
        ["POST api/FormDrafts/cleanup"] = ["borradores.limpiar"],
        ["GET api/FormDrafts/check/{templateId}/{userName}"] = ["borradores.ver", "formularios.llenar", "borradores.guardar"],
        ["POST api/Images/prefetch"] = ["formularios.ver", "formularios.llenar", "formularios.editar", "trazabilidad.ver", "firmas.ver"],
        ["GET api/Images/diagnostico"] = ["mantenimiento.ejecutar"],
        ["GET api/Indicadores"] = ["indicadores.ver"],
        ["POST api/Indicadores"] = ["indicadores.editar"],
        ["PUT api/Indicadores/{id}"] = ["indicadores.editar"],
        ["DELETE api/Indicadores/{id}"] = ["indicadores.editar"],
        ["GET api/LotesInventario"] = 
            ["lotes.ver", "recorrido.ver", "clasificacion.ver", "costos.ver", "lotes.resumen", "formularios.llenar", "formularios.editar", "trazabilidad.ver", "trazabilidad.configurar", "balance.ver"],
        ["GET api/LotesInventario/disponibles"] = 
            ["lotes.ver", "recorrido.ver", "clasificacion.ver", "costos.ver", "lotes.resumen", "formularios.llenar", "formularios.editar", "trazabilidad.ver", "trazabilidad.configurar", "balance.ver"],
        ["GET api/LotesInventario/{id:int}"] = 
            ["lotes.ver", "recorrido.ver", "clasificacion.ver", "costos.ver", "lotes.resumen", "formularios.llenar", "formularios.editar", "trazabilidad.ver", "trazabilidad.configurar", "balance.ver"],
        ["GET api/LotesInventario/numero/{numeroLote}"] = 
            ["lotes.ver", "recorrido.ver", "clasificacion.ver", "costos.ver", "lotes.resumen", "formularios.llenar", "formularios.editar", "trazabilidad.ver", "trazabilidad.configurar", "balance.ver"],
        ["GET api/LotesInventario/arbol/{numeroLote}"] = 
            ["lotes.ver", "recorrido.ver", "clasificacion.ver", "costos.ver", "lotes.resumen", "formularios.llenar", "formularios.editar", "trazabilidad.ver", "trazabilidad.configurar", "balance.ver"],
        ["GET api/LotesInventario/raices"] = 
            ["lotes.ver", "recorrido.ver", "clasificacion.ver", "costos.ver", "lotes.resumen", "formularios.llenar", "formularios.editar", "trazabilidad.ver", "trazabilidad.configurar", "balance.ver"],
        ["GET api/LotesInventario/stats"] = 
            ["lotes.ver", "recorrido.ver", "clasificacion.ver", "costos.ver", "lotes.resumen", "formularios.llenar", "formularios.editar", "trazabilidad.ver", "trazabilidad.configurar", "balance.ver"],
        ["POST api/LotesInventario"] = ["lotes.editar"],
        ["POST api/LotesInventario/bulk"] = ["lotes.editar"],
        ["PUT api/LotesInventario/{id:int}"] = ["lotes.editar"],
        ["PUT api/LotesInventario/{id:int}/consumir"] = ["lotes.editar"],
        ["POST api/LotesInventario/consumir-cantidad"] = ["lotes.editar"],
        ["POST api/LotesInventario/registrar-traspaso"] = ["lotes.editar"],
        ["GET api/LotesInventario/movimientos/{numeroLote}"] = 
            ["lotes.ver", "recorrido.ver", "clasificacion.ver", "costos.ver", "lotes.resumen", "formularios.llenar", "formularios.editar", "trazabilidad.ver", "trazabilidad.configurar", "balance.ver"],
        ["GET api/LotesInventario/movimientos"] = 
            ["lotes.ver", "recorrido.ver", "clasificacion.ver", "costos.ver", "lotes.resumen", "formularios.llenar", "formularios.editar", "trazabilidad.ver", "trazabilidad.configurar", "balance.ver"],
        ["PUT api/LotesInventario/consumir-por-numero/{numeroLote}"] = ["lotes.editar"],
        ["PUT api/LotesInventario/{id:int}/liberar"] = ["lotes.editar"],
        ["GET api/LotesInventario/cambio-proceso-resumen"] = 
            ["lotes.ver", "recorrido.ver", "clasificacion.ver", "costos.ver", "lotes.resumen", "formularios.llenar", "formularios.editar", "trazabilidad.ver", "trazabilidad.configurar", "balance.ver"],
        ["DELETE api/LotesInventario/{id:int}"] = ["lotes.eliminar"],
        ["DELETE api/LotesInventario/numero/{numeroLote}"] = ["lotes.eliminar"],
        ["POST api/LotesInventario/sincronizar-desde-formularios"] = ["lotes.editar"],
        ["GET api/LotesInventario/resumen-pd04"] = 
            ["lotes.resumen", "lotes.ver", "clasificacion.ver", "recorrido.ver", "plan.ver", "trazabilidad.configurar", "costos.ver"],
        ["GET api/LotesInventario/resumen-produccion"] = 
            ["lotes.resumen", "lotes.ver", "clasificacion.ver", "recorrido.ver", "plan.ver", "trazabilidad.configurar", "costos.ver"],
        ["GET api/LotesInventario/formularios-produccion"] = 
            ["lotes.resumen", "lotes.ver", "clasificacion.ver", "recorrido.ver", "plan.ver", "trazabilidad.configurar", "costos.ver"],
        ["POST api/LotesInventario/clasificar-producto"] = ["lotes.clasificar"],
        ["GET api/Mantenimiento/diagnostico-bd"] = ["mantenimiento.ejecutar"],
        ["GET api/Mantenimiento/preview-quitar-25mmfe"] = ["mantenimiento.ejecutar"],
        ["POST api/Mantenimiento/quitar-25mmfe"] = ["mantenimiento.ejecutar"],
        ["GET api/Mantenimiento/notas-faltantes"] = ["mantenimiento.ejecutar"],
        ["POST api/Mantenimiento/copiar-notas-versiones"] = ["mantenimiento.ejecutar"],
        ["GET api/Personal"] = ["personal.ver", "personal.indicadores"],
        ["GET api/Personal/{id:int}"] = ["personal.ver", "personal.indicadores"],
        ["GET api/Personal/incumplimientos"] = ["personal.indicadores", "personal.ver"],
        ["GET api/Personal/indicadores"] = ["personal.indicadores", "personal.ver"],
        ["GET api/Personal/extraidos"] = ["personal.ver", "personal.indicadores"],
        ["POST api/Personal"] = ["personal.editar"],
        ["PUT api/Personal/{id:int}"] = ["personal.editar"],
        ["DELETE api/Personal/{id:int}"] = ["personal.eliminar"],
        ["GET api/Personal/estandares"] = ["personal.ver", "personal.indicadores"],
        ["POST api/Personal/estandares"] = ["personal.estandares"],
        ["PUT api/Personal/estandares/{id:int}"] = ["personal.estandares"],
        ["DELETE api/Personal/estandares/{id:int}"] = ["personal.estandares"],
        ["GET api/ProductionPlans"] = ["plan.ver"],
        ["GET api/ProductionPlans/historial"] = ["plan.ver"],
        ["POST api/ProductionPlans"] = ["plan.editar"],
        ["GET api/Novedades"] = ["novedades.ver"],
        ["GET api/Novedades/pendientes"] = ["novedades.ver"],
        ["POST api/Novedades/leidas"] = ["novedades.ver"],
        ["GET api/Novedades/admin"] = ["novedades.publicar"],
        ["GET api/Novedades/{id:int}/lecturas"] = ["novedades.lecturas"],
        ["POST api/Novedades"] = ["novedades.publicar"],
        ["PUT api/Novedades/{id:int}"] = ["novedades.publicar"],
        ["DELETE api/Novedades/{id:int}"] = ["novedades.publicar"],
        ["GET api/Signatures/pending"] = 
            ["firmas.ver", "formularios.llenar", "formularios.editar", "formularios.ver", "firmas.auditoria", "plantillas.crear", "plantillas.editar"],
        ["POST api/Signatures/sign/{formId}"] = ["firmas.firmar"],
        ["POST api/Signatures/sign-multiple"] = ["firmas.firmar"],
        ["GET api/Signatures/history/{formId}"] = 
            ["firmas.ver", "formularios.llenar", "formularios.editar", "formularios.ver", "firmas.auditoria", "plantillas.crear", "plantillas.editar"],
        ["GET api/Signatures/stats"] = 
            ["firmas.ver", "formularios.llenar", "formularios.editar", "formularios.ver", "firmas.auditoria", "plantillas.crear", "plantillas.editar"],
        ["GET api/Signatures/puestos"] = 
            ["firmas.ver", "formularios.llenar", "formularios.editar", "formularios.ver", "firmas.auditoria", "plantillas.crear", "plantillas.editar"],
        ["POST api/Signatures/reject/{formId}"] = ["firmas.firmar"],
        ["POST api/Signatures/hide-multiple"] = ["firmas.gestionar"],
        ["POST api/Signatures/unhide-multiple"] = ["firmas.gestionar"],
        ["POST api/Signatures/unlock-multiple"] = ["firmas.gestionar"],
        ["GET api/Signatures/timing-report"] = 
            ["firmas.ver", "formularios.llenar", "formularios.editar", "formularios.ver", "firmas.auditoria", "plantillas.crear", "plantillas.editar"],
        ["GET api/Signatures/rejections"] = 
            ["firmas.ver", "formularios.llenar", "formularios.editar", "formularios.ver", "firmas.auditoria", "plantillas.crear", "plantillas.editar"],
        ["PUT api/Signatures/update-date/{signatureId}"] = ["firmas.corregir", "firmas.auditoria_editar"],
        ["POST api/Signatures/audit-move-signatures-massive"] = ["firmas.auditoria_editar"],
        ["POST api/Signatures/audit-clear-signatures-massive"] = ["firmas.auditoria_editar"],
        ["POST api/Signatures/audit-fix-signer-names"] = ["firmas.auditoria_editar"],
        ["GET api/Signatures/audit-forms"] = ["firmas.auditoria"],
        ["PUT api/Signatures/audit-update-date/{formId}"] = ["firmas.auditoria_editar"],
        ["POST api/Signatures/audit-update-date-massive"] = ["firmas.auditoria_editar"],
        ["GET api/Tableros"] = ["indicadores.ver"],
        ["POST api/Tableros"] = ["indicadores.editar"],
        ["PUT api/Tableros/{id}"] = ["indicadores.editar"],
        ["DELETE api/Tableros/{id}"] = ["indicadores.editar"],
        ["GET api/SourceForms"] = ["formularios.llenar", "formularios.editar", "formularios.ver", "plantillas.crear", "plantillas.editar"],
        ["GET api/SourceForms/{id}"] = ["formularios.llenar", "formularios.editar", "formularios.ver", "plantillas.crear", "plantillas.editar"],
        ["POST api/SourceForms"] = ["plantillas.editar"],
        ["PUT api/SourceForms/{id}"] = ["plantillas.editar"],
        ["DELETE api/SourceForms/{id}"] = ["plantillas.editar"],
        ["POST api/SourceForms/query"] = ["formularios.llenar", "formularios.editar", "formularios.ver", "plantillas.crear", "plantillas.editar"],
        ["GET api/SourceForms/types"] = ["formularios.llenar", "formularios.editar", "formularios.ver", "plantillas.crear", "plantillas.editar"],
        ["GET api/SourceForms/by-type/{formType}"] = ["formularios.llenar", "formularios.editar", "formularios.ver", "plantillas.crear", "plantillas.editar"],
        ["GET api/SourceForms/by-date/{date}"] = ["formularios.llenar", "formularios.editar", "formularios.ver", "plantillas.crear", "plantillas.editar"],
        ["POST api/SourceForms/{id}/select-rows"] = ["formularios.llenar", "formularios.editar", "formularios.ver", "plantillas.crear", "plantillas.editar"],
        ["GET api/SourceForms/latest/{formType}"] = ["formularios.llenar", "formularios.editar", "formularios.ver", "plantillas.crear", "plantillas.editar"],
        ["POST api/TemplatePresets/create-15-tinas"] = ["plantillas.bpm", "plantillas.crear"],
        ["GET api/TemplatePresets/available"] = ["plantillas.crear", "plantillas.bpm"],
        ["GET api/Templates"] =
            ["plantillas.ver", "plantillas.crear", "plantillas.editar", "formularios.llenar", "formularios.editar", "formularios.ver", "formularios.diarios", "firmas.ver", "firmas.auditoria", "documentos.ver", "trazabilidad.ver", "trazabilidad.configurar", "balance.ver", "lotes.resumen", "lotes.ver", "clasificacion.ver", "recorrido.ver", "plan.ver", "erp.ver", "consumos.ver", "indicadores.ver", "cumplimiento.ver", "alertas.ver", "personal.ver"],
        ["GET api/Templates/all"] = 
            ["plantillas.ver", "plantillas.crear", "plantillas.editar", "formularios.llenar", "formularios.editar", "formularios.ver", "formularios.diarios", "firmas.ver", "firmas.auditoria", "documentos.ver", "trazabilidad.ver", "trazabilidad.configurar", "balance.ver", "lotes.resumen", "lotes.ver", "clasificacion.ver", "recorrido.ver", "plan.ver", "erp.ver", "consumos.ver", "indicadores.ver", "cumplimiento.ver", "alertas.ver", "personal.ver"],
        ["GET api/Templates/drafts"] = ["plantillas.ver", "formularios.llenar", "formularios.editar", "documentos.ver"],
        ["GET api/Templates/{id}"] = 
            ["plantillas.ver", "plantillas.crear", "plantillas.editar", "formularios.llenar", "formularios.editar", "formularios.ver", "formularios.diarios", "firmas.ver", "firmas.auditoria", "documentos.ver", "trazabilidad.ver", "trazabilidad.configurar", "balance.ver", "lotes.resumen", "lotes.ver", "clasificacion.ver", "recorrido.ver", "plan.ver", "erp.ver", "consumos.ver", "indicadores.ver", "cumplimiento.ver", "alertas.ver", "personal.ver"],
        ["GET api/Templates/{id}/with-default-columns"] = 
            ["plantillas.ver", "plantillas.crear", "plantillas.editar", "formularios.llenar", "formularios.editar", "formularios.ver", "formularios.diarios", "firmas.ver", "firmas.auditoria", "documentos.ver", "trazabilidad.ver", "trazabilidad.configurar", "balance.ver", "lotes.resumen", "lotes.ver", "clasificacion.ver", "recorrido.ver", "plan.ver", "erp.ver", "consumos.ver", "indicadores.ver", "cumplimiento.ver", "alertas.ver", "personal.ver"],
        ["POST api/Templates"] = ["plantillas.crear", "plantillas.bpm"],
        ["PUT api/Templates/{id}"] = ["plantillas.editar"],
        ["DELETE api/Templates/{id}"] = ["plantillas.eliminar"],
        ["GET api/Templates/{id}/versions/history"] = 
            ["plantillas.ver", "plantillas.crear", "plantillas.editar", "formularios.llenar", "formularios.editar", "formularios.ver", "formularios.diarios", "firmas.ver", "firmas.auditoria", "documentos.ver", "trazabilidad.ver", "trazabilidad.configurar", "balance.ver", "lotes.resumen", "lotes.ver", "clasificacion.ver", "recorrido.ver", "plan.ver", "erp.ver", "consumos.ver", "indicadores.ver", "cumplimiento.ver", "alertas.ver", "personal.ver"],
        ["GET api/Templates/{id}/versions/{version}"] = 
            ["plantillas.ver", "plantillas.crear", "plantillas.editar", "formularios.llenar", "formularios.editar", "formularios.ver", "formularios.diarios", "firmas.ver", "firmas.auditoria", "documentos.ver", "trazabilidad.ver", "trazabilidad.configurar", "balance.ver", "lotes.resumen", "lotes.ver", "clasificacion.ver", "recorrido.ver", "plan.ver", "erp.ver", "consumos.ver", "indicadores.ver", "cumplimiento.ver", "alertas.ver", "personal.ver"],
        ["GET api/Templates/{id}/versions/compare"] = ["plantillas.ver"],
        ["GET api/Templates/{id}/versions/{version}/forms"] = ["plantillas.ver"],
        ["POST api/Templates/changelog/import-from-versions"] = ["plantillas.editar"],
        ["GET api/Templates/{id}/changelog"] = ["plantillas.ver"],
        ["POST api/Templates/{id}/changelog"] = ["plantillas.editar"],
        ["DELETE api/Templates/changelog/{entryId}"] = ["plantillas.editar"],
        ["GET api/Tickets"] = ["mensajes.propios", "mensajes.responder"],
        ["POST api/Tickets"] = ["mensajes.crear"],
        ["PUT api/Tickets/{id}"] = ["mensajes.responder"],
        ["GET api/Tickets/rutas"] = ["mensajes.crear", "mensajes.responder"],
        ["PUT api/Tickets/rutas"] = ["mensajes.responder"],
        ["GET api/Tickets/viewers"] = ["mensajes.crear", "mensajes.responder"],
        ["PUT api/Tickets/viewers"] = ["mensajes.responder"],
        ["GET api/Traceability/lotes"] = ["trazabilidad.ver", "balance.ver", "recorrido.ver", "trazabilidad.configurar"],
        ["GET api/Traceability/lote/{numeroLote}"] = ["trazabilidad.ver", "balance.ver", "recorrido.ver", "trazabilidad.configurar"],
        ["POST api/TrazabilidadLotes/cierre"] = ["lotes.editar"],
        ["POST api/TrazabilidadLotes/aristas"] = ["lotes.editar"],
        ["GET api/TrazabilidadLotes/composicion/{numeroLote}"] = 
            ["trazabilidad.ver", "lotes.ver", "clasificacion.ver", "recorrido.ver", "balance.ver", "formularios.llenar", "formularios.editar", "trazabilidad.configurar"],
        ["GET api/TrazabilidadLotes/mapa/{numeroLote}"] = 
            ["trazabilidad.ver", "lotes.ver", "clasificacion.ver", "recorrido.ver", "balance.ver", "formularios.llenar", "formularios.editar", "trazabilidad.configurar"],
        ["POST api/FilledForms/{id}/duplicar"] = ["formularios.duplicar"],
        ["PATCH api/FilledForms/{id}/vista-rapida"] = ["formularios.editar_rapido"],
    };

    public static bool AppliesTo(ControllerActionDescriptor action) =>
        action.AttributeRouteInfo?.Template?.StartsWith("api/", StringComparison.OrdinalIgnoreCase) == true
        && action.ControllerName != "Proxy"
        && !string.Equals(action.AttributeRouteInfo.Template, "api/Images/proxy", StringComparison.OrdinalIgnoreCase)
        && !string.Equals(action.AttributeRouteInfo.Template, "api/Images/soporte", StringComparison.OrdinalIgnoreCase);

    public static bool IsAllowed(string method, ControllerActionDescriptor action, HashSet<string> permissions) =>
        Rules.TryGetValue($"{method} {action.AttributeRouteInfo?.Template}", out var required)
        && required.Any(permissions.Contains);
}
