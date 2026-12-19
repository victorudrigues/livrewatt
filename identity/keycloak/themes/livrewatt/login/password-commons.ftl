<#--
  Cópia do password-commons.ftl do tema base do Keycloak 26.7.5, com uma única mudança: a caixa
  "Sair dos outros dispositivos" já vem marcada. A macro aparece ao trocar a senha (inclusive a
  temporária definida pelo administrador) e ao cadastrar o autenticador; marcada, a troca encerra
  as outras sessões da pessoa e o back-channel logout derruba o cookie delas no gateway (ADR 0006).
  Ao atualizar o Keycloak, compare com o arquivo do tema base da nova versão.
-->
<#macro logoutOtherSessions>
    <div id="kc-form-options" class="${properties.kcFormOptionsClass!}">
        <div class="${properties.kcFormOptionsWrapperClass!}">
            <div class="checkbox">
                <label>
                    <input type="checkbox" id="logout-sessions" name="logout-sessions" value="on" checked>
                    ${msg("logoutOtherSessions")}
                </label>
            </div>
        </div>
    </div>
</#macro>
