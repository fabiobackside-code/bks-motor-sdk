-- Atalho de layout: 'account text(20), amount decimal, pin text(6) optional sensitive' vira JSON Schema.
CREATE OR REPLACE FUNCTION bks.fcnLayout(pFields text)
RETURNS jsonb
LANGUAGE plpgsql
IMMUTABLE
AS $$
DECLARE
    vItem       text;
    vParts      text[];
    vProperty   jsonb;
    vProperties jsonb := '{}';
    vRequired   jsonb := '[]';
BEGIN
    FOREACH vItem IN ARRAY string_to_array(coalesce(pFields, ''), ',') LOOP
        CONTINUE WHEN btrim(vItem) = '' AND btrim(pFields) = '';

        vParts := regexp_match(btrim(vItem),
            '^([A-Za-z][A-Za-z0-9]*)\s+(text|decimal|integer|boolean|date|timestamp|uuid)(?:\((\d+)\))?(\s+optional)?(\s+sensitive)?$');
        IF vParts IS NULL OR (vParts[3] IS NOT NULL AND vParts[2] <> 'text') THEN
            RAISE EXCEPTION 'bks.fcnLayout: campo fora do formato: "%"', btrim(vItem) USING ERRCODE = '22023';
        END IF;
        IF vProperties ? vParts[1] THEN
            RAISE EXCEPTION 'bks.fcnLayout: campo repetido: "%"', vParts[1] USING ERRCODE = '22023';
        END IF;

        vProperty := CASE vParts[2]
            WHEN 'text'      THEN '{"type":"string"}'
            WHEN 'decimal'   THEN '{"type":"number"}'
            WHEN 'integer'   THEN '{"type":"integer"}'
            WHEN 'boolean'   THEN '{"type":"boolean"}'
            WHEN 'date'      THEN '{"type":"string","format":"date"}'
            WHEN 'timestamp' THEN '{"type":"string","format":"date-time"}'
            WHEN 'uuid'      THEN '{"type":"string","format":"uuid"}'
        END::jsonb;

        IF vParts[3] IS NOT NULL THEN
            vProperty := vProperty || jsonb_build_object('maxLength', vParts[3]::integer);
        END IF;
        IF vParts[5] IS NOT NULL THEN
            vProperty := vProperty || '{"x-sensitive":true}';
        END IF;
        IF vParts[4] IS NULL THEN
            vRequired := vRequired || to_jsonb(vParts[1]);
        END IF;
        vProperties := vProperties || jsonb_build_object(vParts[1], vProperty);
    END LOOP;

    RETURN jsonb_build_object(
        'type', 'object', 'properties', vProperties, 'required', vRequired, 'additionalProperties', false);
END $$;
