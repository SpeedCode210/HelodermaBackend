# Heloderma Backend

Repository for the Heloderma application API.

## Current Features

- Autocomplete suggestions for medication names from the Algerian and French markets.
- Autocomplete suggestions for diseases names, in Arabic, English and French.

## Environment variables to set up in .env
```
HUGGING_FACE_TOKEN=
```

## Sources

### Data sources for medication denominations
- https://platform.who.int/docs/default-source/mca-documents/policy-documents/essential-medicines-and-equipment/DZA-CH-43-01-EMD-2018-fra-List-Essential-Medicines.pdf
- https://base-donnees-publique.medicaments.gouv.fr/telechargement

### Data sources for disease denominations
- https://huggingface.co/datasets/nisten/all-human-diseases
- https://www.ramq.gouv.qc.ca/fr/professionnels/media/33761
- https://icd.who.int/browse/2025-01/mms/ar
